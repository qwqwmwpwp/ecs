using System;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using UnityEngine;

// 文件概述：将 Unity Collider 创作数据转换为 ECS 物理组件。
namespace qwq
{
    /// <summary>
    /// Unity 物理对象创作组件：运行时将 GameObject Collider 转换为 ECS 物理实体。
    /// </summary>
    public class PhysicsBodyAuthoring : MonoBehaviour
    {
        /// <summary>碰撞响应策略。</summary>
        [SerializeField] private CollisionResponsePolicy collisionResponse = CollisionResponsePolicy.Collide;
        /// <summary>刚体质量。</summary>
        [SerializeField] private float mass = 1f;
        /// <summary>线性和角向阻尼。</summary>
        [SerializeField] private float drag;
        /// <summary>重力影响倍率。</summary>
        [SerializeField] private float gravityScale = 1f;
        /// <summary>是否按静态或运动学刚体处理。</summary>
        [SerializeField] private bool isKinematic;

        // 运行时生成的 Unity Physics 碰撞体 Blob。
        private BlobAssetReference<Unity.Physics.Collider> physicsCollider;
        // 当前 GameObject 对应的 ECS 实体。
        private Entity _entity = Entity.Null;
        // ECS 世界引用。
        private World _world;

        /// <summary>
        /// 创建 ECS 实体，并添加变换、物理参数、碰撞体、速度和质量组件。
        /// </summary>
        private void Start()
        {
            _world = ECSRunner.Instance?.GetWorld();
            if (_world == null)
            {
                Debug.LogError("ECS 未初始化");
                return;
            }

            var unityCollider = GetComponent<UnityEngine.Collider>();
            if (unityCollider == null)
            {
                Debug.LogError("缺少 Unity Collider");
                return;
            }

            _entity = _world.CreateEntity();
            physicsCollider = GetColliderAsset(unityCollider, collisionResponse);

            _world.AddComponent(_entity, new LocalTransform
            {
                Position = transform.position,
                Rotation = transform.rotation,
                Scale = transform.localScale
            });

            _world.AddComponent(_entity, new LocalToWorld
            {
                Value = Matrix4x4.identity
            });

            _world.AddComponent(_entity, new PhysicsComponent
            {
                Drag = drag
            });

            _world.AddComponent(_entity, new PhysicsColliderComponent
            {
                Value = physicsCollider
            });

            _world.AddComponent(_entity, new PhysicsVelocityComponent
            {
                Linear = Vector3.zero,
                Angular = Vector3.zero
            });

            _world.AddComponent(_entity, new PhysicsMassComponent
            {
                Mass = mass,
                GravityScale = gravityScale,
                IsKinematic = isKinematic
            });
        }

        /// <summary>
        /// 将 ECS 物理模拟后的 LocalTransform 同步回 GameObject Transform。
        /// </summary>
        private void Update()
        {
            if (_world == null || _entity == Entity.Null || !_world.HasComponent<LocalTransform>(_entity))
                return;

            var localTransform = _world.GetComponent<LocalTransform>(_entity);
            transform.SetPositionAndRotation(localTransform.Position, localTransform.Rotation);
            transform.localScale = localTransform.Scale;
        }

        /// <summary>
        /// 销毁对应 ECS 实体，并释放运行时生成的碰撞体 Blob。
        /// </summary>
        private void OnDestroy()
        {
            if (_world != null && _entity != Entity.Null)
                _world.DestroyEntity(_entity);

            if (physicsCollider.IsCreated)
                physicsCollider.Dispose();
        }

        /// <summary>
        /// 根据 Unity Collider 类型创建 Unity Physics Collider Blob。
        /// </summary>
        public BlobAssetReference<Unity.Physics.Collider> GetColliderAsset(UnityEngine.Collider collider, CollisionResponsePolicy collisionResponse)
        {
            var mat = Unity.Physics.Material.Default;
            mat.CollisionResponse = collisionResponse;

            BlobAssetReference<Unity.Physics.Collider> asset;

            if (collider is UnityEngine.BoxCollider bc)
            {
                // BoxCollider 尺寸需要合并 GameObject 缩放，中心点暂按局部原点处理。
                BoxGeometry geo = new BoxGeometry
                {
                    Size = new float3(bc.size) * new float3(bc.transform.localScale),
                    Orientation = quaternion.identity,
                    Center = float3.zero
                };

                asset = Unity.Physics.BoxCollider.Create(geo, CollisionFilter.Default, mat);
            }
            else if (collider is UnityEngine.SphereCollider sc)
            {
                // 球体半径使用最大轴缩放，保证非等比缩放下碰撞体能完整包围可视体。
                float scale = math.max(math.max(collider.transform.localScale.x, collider.transform.localScale.y), collider.transform.localScale.z);

                SphereGeometry geo = new SphereGeometry
                {
                    Radius = sc.radius * scale,
                    Center = float3.zero
                };

                asset = Unity.Physics.SphereCollider.Create(geo, CollisionFilter.Default, mat);
            }
            else
            {
                throw new Exception($"Collider of type {collider.GetType()} not supported.");
            }

            return asset;
        }
    }
}
