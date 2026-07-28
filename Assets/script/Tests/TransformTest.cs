using UnityEngine;

// 文件概述：提供变换与渲染 ECS 流程的 Unity 场景测试组件。
namespace qwq
{
    /// <summary>
    /// 变换与渲染测试组件：将 GameObject 配置同步为 ECS 实体，并注册渲染资源。
    /// </summary>
    public class TransformTest : MonoBehaviour
    {
        [Header("渲染配置")]
        public bool disableOriginalRenderer = true;

        [SerializeField]
        public LocalTransform localTransform;

        private Entity _entity = Entity.Null;
        private World _world;
        private TransformSystemGroup _group;

        public Entity Entity => _entity;
        public World World => _world;
        public bool HasEntity => _world != null && _entity != Entity.Null;

        private void Awake()
        {
            var runner = ECSRunner.Instance;
            _world = runner?.GetWorld();
            _group = runner?.GetTransformSystemGroup();

            if (_world == null || _group == null)
            {
                Debug.LogError("ECS 未初始化");
                enabled = false;
                return;
            }

            _entity = _world.CreateEntity();
            _world.AddComponent(_entity, new LocalTransform
            {
                Position = transform.position,
                Rotation = transform.rotation,
                Scale = transform.localScale
            });
            _world.AddComponent(_entity, new LocalToWorld { Value = Matrix4x4.identity });
        }

        private void Start()
        {
            if (!HasEntity)
                return;

            var meshFilter = GetComponent<MeshFilter>();
            var meshRenderer = GetComponent<MeshRenderer>();
            if (meshFilter != null && meshRenderer != null && meshFilter.sharedMesh != null)
            {
                int meshId = GetInstanceID();
                int matId = meshId + 1;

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

        private void Update()
        {
            if (HasEntity)
                localTransform = _world.GetComponent<LocalTransform>(_entity);
        }

        private void OnDestroy()
        {
            if (!HasEntity)
                return;

            _world.DestroyEntity(_entity);
            _entity = Entity.Null;
        }
    }
}
