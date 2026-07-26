using UnityEngine;

namespace qwq
{
    // ECS 框架入口，通过 Unity 生命周期驱动 World 更新
    public class ECSRunner : MonoBehaviour
    {
        private World _world;
        private TransformSystemGroup _transformSystemGroup;

        // 场景加载前自动初始化，创建隐藏的单例对象
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            var runnerObject = new GameObject("ECSRunner");
            runnerObject.hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector;
            Object.DontDestroyOnLoad(runnerObject);
            runnerObject.AddComponent<ECSRunner>();
        }

        private void Awake()
        {
            _world = new World();
            Debug.Log("qwq");
        }

        private void Start()
        {
            RegisterSystems();
        }

        // 每帧驱动 World 更新
        private void Update()
        {
            _world?.Update();
        }

        private void OnDestroy()
        {
            _world = null;
        }

        // 注册系统（子类重写）
        private void RegisterSystems()
        {
            _transformSystemGroup = new TransformSystemGroup();
            _world.AddSystem(_transformSystemGroup);
        }

        // 获取 TransformSystemGroup（用于注册 Mesh/Material 到渲染系统）
        public TransformSystemGroup GetTransformSystemGroup() => _transformSystemGroup;

        // 获取 World 实例
        public World GetWorld()
        {
            return _world;
        }

        // 全局单例引用
        public static ECSRunner Instance { get; private set; }

        private void OnEnable()
        {
            Instance = this;
        }

        private void OnDisable()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}