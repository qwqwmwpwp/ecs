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

        private BlobAssetReference<Unity.Physics.Collider> physicsCollider;
        private Entity _entity = Entity.Null;
        private World _world;

        private void Start()
        {
            var transformTest = GetComponent<TransformTest>();
            var unityCollider = GetComponent<UnityEngine.Collider>();
            if (transformTest == null || !transformTest.HasEntity || unityCollider == null)
            {
                Debug.LogError("物理初始化失败");
                enabled = false;
                return;
            }

            _world = transformTest.World;
            _entity = transformTest.Entity;
            physicsCollider = GetColliderAsset(unityCollider, collisionResponse);

            _world.AddComponent(_entity, new PhysicsComponent { Drag = drag });
            _world.AddComponent(_entity, new PhysicsColliderComponent { Value = physicsCollider });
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

        private void OnDestroy()
        {
            if (_world != null && _entity != Entity.Null)
            {
                _world.RemoveComponent<PhysicsComponent>(_entity);
                _world.RemoveComponent<PhysicsColliderComponent>(_entity);
                _world.RemoveComponent<PhysicsVelocityComponent>(_entity);
                _world.RemoveComponent<PhysicsMassComponent>(_entity);
            }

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
