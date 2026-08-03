using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Physics;
using UnityEngine;
using EcsEntity = qwq.Entity;
using PhysicsEntity = Unity.Entities.Entity;

// 文件概述：桥接自定义 ECS 组件与 Unity Physics 多线程模拟流程。
namespace qwq
{
    /// <summary>
    /// 主线程提取和回写 ECS 数据，使用 Unity Job System 并行构建刚体并执行物理模拟。
    /// </summary>
    public sealed class PhysicsSystem : ISystem
    {
        private const float FixedDeltaTime = 0.02f;
        private const int MaxStepsPerFrame = 4;
        private const int SolverIterations = 5;

        private static readonly float3 Gravity = new float3(0f, -9.81f, 0f);

        private BlobAssetStore _colliderStore;
        private PhysicsWorld _physicsWorld;
        private Simulation _simulation;
        private float _accumulatedTime;
        private bool _created;

        public bool RunOnMainThread => true;
        public BlobAssetStore ColliderStore => _colliderStore;
        public PhysicsWorld PhysicsWorld => _physicsWorld;

        public void OnCreate(ref SystemState state)
        {
            _colliderStore = new BlobAssetStore(128);
            _physicsWorld = new PhysicsWorld(0, 0, 0);
            _simulation = Simulation.Create();
            _created = true;
        }

        public void OnDestroy(ref SystemState state)
        {
            if (!_created)
                return;

            _simulation.Dispose();
            _physicsWorld.Dispose();
            _colliderStore.Dispose();
            _created = false;
        }

        public void OnUpdate(ref SystemState state)
        {
            _accumulatedTime += Time.deltaTime;

            int stepCount = 0;
            while (_accumulatedTime >= FixedDeltaTime && stepCount < MaxStepsPerFrame)
            {
                Step(state.World, FixedDeltaTime);
                _accumulatedTime -= FixedDeltaTime;
                stepCount++;
            }

            if (stepCount == MaxStepsPerFrame && _accumulatedTime >= FixedDeltaTime)
                _accumulatedTime = 0f;
        }

        private void Step(World world, float timeStep)
        {
            var dynamicInputs = new List<BodyInput>();
            var staticInputs = new List<BodyInput>();

            GatherBodies(world, dynamicInputs, staticInputs);

            _physicsWorld.Reset(staticInputs.Count, dynamicInputs.Count, 0);

            var allInputs = new BodyInput[dynamicInputs.Count + staticInputs.Count];
            dynamicInputs.CopyTo(allInputs, 0);
            staticInputs.CopyTo(allInputs, dynamicInputs.Count);

            using var inputArray = new NativeArray<BodyInput>(allInputs, Allocator.TempJob);
            using var dynamicEntities = new NativeArray<EcsEntity>(dynamicInputs.Count, Allocator.TempJob);
            using var outputs = new NativeArray<BodyOutput>(dynamicInputs.Count, Allocator.TempJob);

            var buildHandle = new BuildBodiesJob
            {
                Inputs = inputArray,
                DynamicCount = dynamicInputs.Count,
                Bodies = _physicsWorld.Bodies,
                MotionDatas = _physicsWorld.MotionDatas,
                MotionVelocities = _physicsWorld.MotionVelocities,
                DynamicEntities = dynamicEntities
            }.Schedule(inputArray.Length, 32);

            buildHandle.Complete();
            _physicsWorld.CollisionWorld.UpdateBodyIndexMap();

            using var buildStaticTree = new NativeReference<int>(1, Allocator.TempJob);

            var broadphaseHandle = _physicsWorld.CollisionWorld.ScheduleBuildBroadphaseJobs(
                ref _physicsWorld,
                timeStep,
                Gravity,
                buildStaticTree.AsReadOnly(),
                default,
                true);

            var stepInput = new SimulationStepInput
            {
                World = _physicsWorld,
                TimeStep = timeStep,
                Gravity = Gravity,
                NumSolverIterations = SolverIterations,
                SynchronizeCollisionWorld = true
            };

            _simulation.ResetSimulationContext(stepInput);
            var simulationHandles = _simulation.ScheduleStepJobs(stepInput, broadphaseHandle, true);

            var outputHandle = new CollectOutputsJob
            {
                Bodies = _physicsWorld.DynamicBodies,
                MotionVelocities = _physicsWorld.MotionVelocities,
                Entities = dynamicEntities,
                Outputs = outputs
            }.Schedule(dynamicInputs.Count, 32, simulationHandles.FinalExecutionHandle);

            outputHandle.Complete();
            simulationHandles.FinalDisposeHandle.Complete();

            ApplyOutputs(world, outputs);
        }

        private static void GatherBodies(
            World world,
            List<BodyInput> dynamicInputs,
            List<BodyInput> staticInputs)
        {
            foreach (var (entity, colliderComponent) in world.GetAll<PhysicsColliderComponent>())
            {
                if (!colliderComponent.Value.IsCreated ||
                    !world.HasComponent<LocalTransform>(entity) ||
                    world.HasComponent<Parent>(entity))
                {
                    continue;
                }

                var transform = world.GetComponent<LocalTransform>(entity);
                bool hasMass = world.HasComponent<PhysicsMassComponent>(entity);
                var mass = hasMass
                    ? world.GetComponent<PhysicsMassComponent>(entity)
                    : new PhysicsMassComponent { Mass = 1f, GravityScale = 1f, IsKinematic = true };

                var velocity = world.HasComponent<PhysicsVelocityComponent>(entity)
                    ? world.GetComponent<PhysicsVelocityComponent>(entity)
                    : default;

                float damping = world.HasComponent<PhysicsComponent>(entity)
                    ? math.max(0f, world.GetComponent<PhysicsComponent>(entity).Drag)
                    : 0f;

                var input = new BodyInput
                {
                    Entity = entity,
                    Position = transform.Position,
                    Rotation = transform.Rotation,
                    Collider = colliderComponent.Value,
                    LinearVelocity = velocity.Linear,
                    AngularVelocity = velocity.Angular,
                    Mass = math.max(0.0001f, mass.Mass),
                    GravityScale = mass.GravityScale,
                    Damping = damping
                };

                if (hasMass && !mass.IsKinematic)
                    dynamicInputs.Add(input);
                else
                    staticInputs.Add(input);
            }
        }

        private static void ApplyOutputs(World world, NativeArray<BodyOutput> outputs)
        {
            for (int i = 0; i < outputs.Length; i++)
            {
                var output = outputs[i];
                if (!world.HasComponent<LocalTransform>(output.Entity))
                    continue;

                ref var transform = ref world.GetComponent<LocalTransform>(output.Entity);
                transform.Position = output.Position;
                transform.Rotation = output.Rotation;

                if (world.HasComponent<PhysicsVelocityComponent>(output.Entity))
                {
                    ref var velocity = ref world.GetComponent<PhysicsVelocityComponent>(output.Entity);
                    velocity.Linear = output.LinearVelocity;
                    velocity.Angular = output.AngularVelocity;
                }
            }
        }

        private struct BodyInput
        {
            public EcsEntity Entity;
            public float3 Position;
            public quaternion Rotation;
            public BlobAssetReference<Unity.Physics.Collider> Collider;
            public float3 LinearVelocity;
            public float3 AngularVelocity;
            public float Mass;
            public float GravityScale;
            public float Damping;
        }

        private struct BodyOutput
        {
            public EcsEntity Entity;
            public float3 Position;
            public quaternion Rotation;
            public float3 LinearVelocity;
            public float3 AngularVelocity;
        }

        [BurstCompile]
        private struct BuildBodiesJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<BodyInput> Inputs;
            public int DynamicCount;
            public NativeArray<RigidBody> Bodies;
            public NativeArray<MotionData> MotionDatas;
            public NativeArray<MotionVelocity> MotionVelocities;
            public NativeArray<EcsEntity> DynamicEntities;

            public void Execute(int index)
            {
                var input = Inputs[index];
                var worldFromBody = new RigidTransform(input.Rotation, input.Position);
                Bodies[index] = new RigidBody
                {
                    WorldFromBody = worldFromBody,
                    Collider = input.Collider,
                    Entity = new PhysicsEntity { Index = input.Entity.Index, Version = input.Entity.Version },
                    Scale = 1f
                };

                if (index >= DynamicCount)
                    return;

                var massProperties = input.Collider.Value.MassProperties;
                var massDistribution = massProperties.MassDistribution;
                MotionVelocities[index] = new MotionVelocity
                {
                    LinearVelocity = input.LinearVelocity,
                    AngularVelocity = input.AngularVelocity,
                    InverseMass = math.rcp(input.Mass),
                    InverseInertia = math.rcp(massDistribution.InertiaTensor * input.Mass),
                    GravityFactor = input.GravityScale,
                    AngularExpansionFactor = massProperties.AngularExpansionFactor
                };

                MotionDatas[index] = new MotionData
                {
                    WorldFromMotion = new RigidTransform(
                        math.mul(worldFromBody.rot, massDistribution.Transform.rot),
                        math.rotate(worldFromBody.rot, massDistribution.Transform.pos) + worldFromBody.pos),
                    BodyFromMotion = massDistribution.Transform,
                    LinearDamping = input.Damping,
                    AngularDamping = input.Damping
                };

                DynamicEntities[index] = input.Entity;
            }
        }

        [BurstCompile]
        private struct CollectOutputsJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<RigidBody> Bodies;
            [ReadOnly] public NativeArray<MotionVelocity> MotionVelocities;
            [ReadOnly] public NativeArray<EcsEntity> Entities;
            public NativeArray<BodyOutput> Outputs;

            public void Execute(int index)
            {
                var body = Bodies[index];
                var velocity = MotionVelocities[index];
                Outputs[index] = new BodyOutput
                {
                    Entity = Entities[index],
                    Position = body.WorldFromBody.pos,
                    Rotation = body.WorldFromBody.rot,
                    LinearVelocity = velocity.LinearVelocity,
                    AngularVelocity = velocity.AngularVelocity
                };
            }
        }
    }
}
