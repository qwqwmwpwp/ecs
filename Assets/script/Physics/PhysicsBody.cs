using Unity.Mathematics;
using Unity.Physics;
using UnityEngine;

// 文件概述：将 Unity Collider 创作数据转换为自定义 ECS 物理组件。
namespace qwq
{
    /// <summary>
    /// GameObject 物理创作组件，仅负责创建 ECS 物理数据，运行时模拟由 PhysicsSystem 驱动。
    /// </summary>
    [RequireComponent(typeof(TransformTest), typeof(UnityEngine.Collider))]
    public sealed class PhysicsBody : MonoBehaviour
    {
        [SerializeField] private CollisionResponsePolicy collisionResponse = CollisionResponsePolicy.Collide;
        [SerializeField] private bool isKinematic;
        [SerializeField, Min(0.0001f)] private float mass = 1f;
        [SerializeField] private float gravityScale = 1f;
        [SerializeField, Min(0f)] private float drag;
        [SerializeField] private Vector3 initialVelocity;
        [SerializeField] private Vector3 initialAngularVelocity;

        private void Start()
        {
            var transformTest = GetComponent<TransformTest>();
            if (!transformTest.HasEntity)
                return;

            var physicsSystem = ECSRunner.Instance?.GetPhysicsSystem();
            if (physicsSystem == null)
            {
                Debug.LogError("ECS 物理系统未初始化", this);
                enabled = false;
                return;
            }

            var collider = ColliderConversion.Convert(
                GetComponent<UnityEngine.Collider>(),
                collisionResponse,
                physicsSystem.ColliderStore);

            var world = transformTest.World;
            var entity = transformTest.Entity;

            world.AddComponent(entity, new PhysicsColliderComponent { Value = collider });
            world.AddComponent(entity, new PhysicsMassComponent
            {
                Mass = math.max(0.0001f, mass),
                GravityScale = gravityScale,
                IsKinematic = isKinematic
            });
            world.AddComponent(entity, new PhysicsVelocityComponent
            {
                Linear = initialVelocity,
                Angular = initialAngularVelocity
            });
            world.AddComponent(entity, new PhysicsComponent { Drag = math.max(0f, drag) });
        }
    }
}
