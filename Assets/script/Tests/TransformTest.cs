using UnityEngine;

// 文件概述：提供变换与渲染 ECS 流程的 Unity 场景测试组件。
namespace qwq
{
    /// <summary>
    /// 变换与渲染测试组件：将 GameObject 配置同步为 ECS 实体，并注册渲染资源。
    /// </summary>
    public class TransformTest : MonoBehaviour
    {
        /// <summary>是否禁用原始 MeshRenderer，仅使用 ECS 渲染路径。</summary>
        [Header("渲染配置")]
        public bool disableOriginalRenderer = true;

        /// <summary>写入 ECS 的测试位置。</summary>
        public Vector3 _position;
        /// <summary>写入 ECS 的测试旋转。</summary>
        public Quaternion _rotation = Quaternion.identity;
        /// <summary>写入 ECS 的测试缩放。</summary>
        public Vector3 _scale = Vector3.one;

        // 当前测试对象对应的 ECS 实体。
        private Entity _entity;
        // ECS 世界引用。
        private World _world;
        // 变换系统组引用，用于注册 Mesh 和 Material。
        private TransformSystemGroup _group;
        // 缓存的本地变换数据，每帧写回 ECS。
        private LocalTransform localTransform;

        /// <summary>
        /// 创建测试实体，初始化变换与渲染组件，并可禁用原始 MeshRenderer。
        /// </summary>
        private void Start()
        {
            _world = ECSRunner.Instance?.GetWorld();
            _group = ECSRunner.Instance?.GetTransformSystemGroup();
            if (_world == null || _group == null)
            {
                Debug.LogError("ECS 未初始化");
                return;
            }

            _entity = _world.CreateEntity();

            localTransform = new LocalTransform
            {
                Position = _position,
                Rotation = _rotation,
                Scale = _scale
            };

            _world.AddComponent(_entity, localTransform);
            _world.AddComponent(_entity, new LocalToWorld
            {
                Value = Matrix4x4.identity
            });

            var meshFilter = GetComponent<MeshFilter>();
            var meshRenderer = GetComponent<MeshRenderer>();
            if (meshFilter != null && meshRenderer != null && meshFilter.sharedMesh != null)
            {
                int meshId = GetInstanceID();
                int matId = GetInstanceID() + 1;

                _group.RenderSystem.RegisterMesh(meshId, meshFilter.sharedMesh);
                _group.RenderSystem.RegisterMaterial(matId, meshRenderer.sharedMaterial);

                _world.AddComponent(_entity, new RenderComponent
                {
                    MeshId = meshId,
                    MaterialId = matId,
                    Visible = true
                });
            }

            if (disableOriginalRenderer && meshRenderer != null)
                meshRenderer.enabled = false;
        }

        /// <summary>
        /// 将 Inspector 中的测试变换值同步到 ECS LocalTransform。
        /// </summary>
        private void Update()
        {
            if (_world == null || _entity == Entity.Null)
                return;

            localTransform.Position = _position;
            localTransform.Rotation = _rotation;
            localTransform.Scale = _scale;

            ref var lt = ref _world.GetComponent<LocalTransform>(_entity);
            lt = localTransform;
        }

        /// <summary>
        /// 销毁测试对象时移除对应 ECS 实体。
        /// </summary>
        private void OnDestroy()
        {
            if (_world != null && _entity != Entity.Null)
                _world.DestroyEntity(_entity);
        }
    }
}
