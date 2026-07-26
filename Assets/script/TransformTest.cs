using UnityEngine;

namespace qwq
{
    /// <summary>
    /// 挂载到 GameObject 上，自动将 Transform 同步到 ECS 的 LocalTransform，
    /// 由 TransformSystemGroup 驱动层级计算和渲染
    /// </summary>
    public class TransformTest : MonoBehaviour
    {
        [Header("渲染配置")]
        public bool disableOriginalRenderer = true;

        public Vector3 _position;
        public Quaternion _rotation = Quaternion.identity;
        public Vector3 _scale = Vector3.one;

        private Entity _entity;
        private World _world;
        private TransformSystemGroup _group;
        private LocalTransform localTransform;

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

        private void OnDestroy()
        {
            if (_world != null && _entity != Entity.Null)
                _world.DestroyEntity(_entity);
        }
    }
}
