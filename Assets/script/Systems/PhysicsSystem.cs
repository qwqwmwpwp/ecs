using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using UnityEngine;

// 文件概述：桥接自定义 ECS 组件与 Unity Physics 模拟流程。
namespace qwq
{
    /// <summary>
    /// Unity Physics 适配系统：将 ECS 组件转换为 PhysicsWorld，执行模拟后回写变换和速度。
    /// </summary>
    public class PhysicsSystem : ISystem
    {
        // 每帧重建的 Unity Physics 世界。
        private Unity.Physics.PhysicsWorld _physicsWorld;
        // Unity Physics 模拟器实例。
        private Simulation _simulation;
        // Blob 资源存储，负责管理物理相关 Blob 生命周期。
        private BlobAssetStore _blobAssetStore;
        // 本帧动态刚体实体缓存。
        private Entity[] _dynamicEntities = new Entity[128];
        // 本帧动态刚体数量。
        private int _dynamicEntityCount;
        // 本帧静态或运动学刚体实体缓存。
        private Entity[] _staticEntities = new Entity[128];
        // 本帧静态或运动学刚体数量。
        private int _staticEntityCount;

        /// <summary>
        /// Unity Physics 访问 UnityEngine.Time，固定在主线程执行。
        /// </summary>
        public bool RunOnMainThread => true;

        /// <summary>
        /// 初始化 PhysicsWorld、Simulation 和 Blob 资源存储。
        /// </summary>
        public void OnCreate(ref SystemState state)
        {
            _physicsWorld = new Unity.Physics.PhysicsWorld(0, 0, 0);
            _simulation = Simulation.Create();
            _blobAssetStore = new BlobAssetStore(1000);
        }

        /// <summary>
        /// 释放 Unity Physics 相关原生资源。
        /// </summary>
        public void OnDestroy(ref SystemState state)
        {
            _blobAssetStore.Dispose();
            _physicsWorld.Dispose();
            _simulation.Dispose();
        }

        /// <summary>
        /// 收集有效物理实体，填充 PhysicsWorld，执行一步模拟并回写动态刚体结果。
        /// </summary>
        public void OnUpdate(ref SystemState state)
        {
            var world = state.World;
            var physicsEntities = world.GetAll<PhysicsComponent>();

            _dynamicEntityCount = 0;
            _staticEntityCount = 0;

            foreach (var (entity, _) in physicsEntities)
            {
                if (!world.HasComponent<LocalTransform>(entity))
                    continue;

                if (!world.HasComponent<PhysicsColliderComponent>(entity))
                    continue;

                if (!world.HasComponent<PhysicsVelocityComponent>(entity))
                    continue;

                if (!world.HasComponent<PhysicsMassComponent>(entity))
                    continue;

                var mass = world.GetComponent<PhysicsMassComponent>(entity);
                if (mass.IsKinematic)
                    AddStaticEntity(entity);
                else
                    AddDynamicEntity(entity);
            }

            if (_dynamicEntityCount == 0 && _staticEntityCount == 0)
                return;

            _physicsWorld.Reset(_staticEntityCount, _dynamicEntityCount, 0);

            FillDynamicBodies(world);
            FillStaticBodies(world);

            _physicsWorld.CollisionWorld.UpdateBodyIndexMap();

            var gravity = new float3(0f, -9.81f, 0f);
            var deltaTime = Time.deltaTime;
            if (deltaTime <= 0f)
                return;

            if (_dynamicEntityCount == 0)
                return;

            if (_staticEntityCount > 0)
                _physicsWorld.CollisionWorld.UpdateStaticTree(ref _physicsWorld);

            _physicsWorld.CollisionWorld.UpdateDynamicTree(ref _physicsWorld, deltaTime, gravity);

            var input = new SimulationStepInput
            {
                World = _physicsWorld,
                TimeStep = deltaTime,
                Gravity = gravity,
                NumSolverIterations = 5,
                SynchronizeCollisionWorld = true
            };

            _simulation.ResetSimulationContext(input);
            _simulation.Step(input);

            WriteBackDynamicBodies(world);
        }

        /// <summary>
        /// 记录动态刚体实体，必要时扩容缓存数组。
        /// </summary>
        private void AddDynamicEntity(Entity entity)
        {
            if (_dynamicEntityCount == _dynamicEntities.Length)
                System.Array.Resize(ref _dynamicEntities, _dynamicEntities.Length * 2);

            _dynamicEntities[_dynamicEntityCount++] = entity;
        }

        /// <summary>
        /// 记录静态或运动学刚体实体，必要时扩容缓存数组。
        /// </summary>
        private void AddStaticEntity(Entity entity)
        {
            if (_staticEntityCount == _staticEntities.Length)
                System.Array.Resize(ref _staticEntities, _staticEntities.Length * 2);

            _staticEntities[_staticEntityCount++] = entity;
        }

        /// <summary>
        /// 将动态实体组件写入 PhysicsWorld 的刚体、运动数据和速度数组。
        /// </summary>
        private void FillDynamicBodies(World world)
        {
            var dynamics = _physicsWorld.DynamicBodies;
            var motionDatas = _physicsWorld.MotionDatas;
            var motionVelocities = _physicsWorld.MotionVelocities;

            for (int i = 0; i < _dynamicEntityCount; i++)
            {
                var entity = _dynamicEntities[i];
                var localTransform = world.GetComponent<LocalTransform>(entity);
                var collider = world.GetComponent<PhysicsColliderComponent>(entity);
                var velocity = world.GetComponent<PhysicsVelocityComponent>(entity);
                var mass = world.GetComponent<PhysicsMassComponent>(entity);
                var physics = world.GetComponent<PhysicsComponent>(entity);
                var rb = CreateRigidBody(entity, localTransform, collider.Value);

                dynamics[i] = rb;

                // Unity Physics 使用倒质量和倒惯量参与求解，质量下限用于避免除零。
                float safeMass = math.max(mass.Mass, 0.0001f);
                float inverseMass = math.rcp(safeMass);
                float3 inverseInertia = math.rcp(rb.Collider.Value.MassProperties.MassDistribution.InertiaTensor * safeMass);
                var massTransform = rb.Collider.Value.MassProperties.MassDistribution.Transform;

                motionVelocities[i] = new MotionVelocity
                {
                    LinearVelocity = velocity.Linear,
                    AngularVelocity = velocity.Angular,
                    InverseInertia = inverseInertia,
                    InverseMass = inverseMass,
                    GravityFactor = mass.GravityScale,
                    AngularExpansionFactor = rb.Collider.Value.MassProperties.AngularExpansionFactor
                };

                // MotionData 使用质心空间，需结合碰撞体质量分布从刚体空间转换。
                motionDatas[i] = new MotionData
                {
                    WorldFromMotion = new RigidTransform(
                        math.mul(rb.WorldFromBody.rot, massTransform.rot),
                        math.rotate(rb.WorldFromBody.rot, massTransform.pos) + rb.WorldFromBody.pos),
                    BodyFromMotion = massTransform,
                    LinearDamping = physics.Drag,
                    AngularDamping = physics.Drag
                };
            }
        }

        /// <summary>
        /// 将静态或运动学实体组件写入 PhysicsWorld 的静态刚体数组。
        /// </summary>
        private void FillStaticBodies(World world)
        {
            var statics = _physicsWorld.StaticBodies;

            for (int i = 0; i < _staticEntityCount; i++)
            {
                var entity = _staticEntities[i];
                var localTransform = world.GetComponent<LocalTransform>(entity);
                var collider = world.GetComponent<PhysicsColliderComponent>(entity);
                var rb = CreateRigidBody(entity, localTransform, collider.Value);

                statics[i] = rb;
            }
        }

        /// <summary>
        /// 根据 ECS 实体、LocalTransform 和 Collider 创建 Unity Physics 刚体描述。
        /// </summary>
        private static RigidBody CreateRigidBody(Entity entity, LocalTransform localTransform, BlobAssetReference<Unity.Physics.Collider> collider)
        {
            return new RigidBody
            {
                WorldFromBody = new RigidTransform(localTransform.Rotation, localTransform.Position),
                Collider = collider,
                Entity = new Unity.Entities.Entity { Index = entity.Index + 1, Version = entity.Version },
                Scale = 1f
            };
        }

        /// <summary>
        /// 将模拟后的动态刚体位姿和速度回写到 ECS 组件。
        /// </summary>
        private void WriteBackDynamicBodies(World world)
        {
            for (int i = 0; i < _dynamicEntityCount; i++)
            {
                var entity = _dynamicEntities[i];
                var motionData = _physicsWorld.MotionDatas[i];
                var motionVelocity = _physicsWorld.MotionVelocities[i];
                var worldFromBody = math.mul(motionData.WorldFromMotion, math.inverse(motionData.BodyFromMotion));

                ref var localTransform = ref world.GetComponent<LocalTransform>(entity);
                localTransform.Position = worldFromBody.pos;
                localTransform.Rotation = worldFromBody.rot;

                ref var velocity = ref world.GetComponent<PhysicsVelocityComponent>(entity);
                velocity.Linear = motionVelocity.LinearVelocity;
                velocity.Angular = motionVelocity.AngularVelocity;
            }
        }
    }
}
