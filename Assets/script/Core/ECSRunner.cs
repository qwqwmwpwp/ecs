using UnityEngine;

// 文件概述：提供 Unity 场景中的 ECS 全局运行入口。
namespace qwq
{
    /// <summary>
    /// ECS 运行入口：在 Unity 生命周期中创建 World，并驱动各系统逐帧更新。
    /// </summary>
    public class ECSRunner : MonoBehaviour
    {
        // 当前运行的 ECS 世界实例。
        private World _world;
        // 在场景物体 Awake 前预先创建的 ECS 世界实例。
        private static World _preloadedWorld;
        // Unity Physics 适配系统，负责物理模拟。
        private PhysicsSystem _physicsSystem;
        // 变换系统组，串行处理父子层级、矩阵计算和渲染提交。
        private TransformSystemGroup _transformSystemGroup;

        /// <summary>
        /// 场景加载前创建隐藏的全局 Runner，确保 ECS 在业务脚本 Start 前可用。
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            _preloadedWorld = new World();

            var runnerObject = new GameObject("ECSRunner");
            runnerObject.hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector;
            Object.DontDestroyOnLoad(runnerObject);
            var ecsRunner = runnerObject.AddComponent<ECSRunner>();
            ecsRunner.RegisterSystems();
        }

        /// <summary>
        /// 初始化 World 实例。
        /// </summary>
        private void Awake()
        {
            Instance = this;
            _world = _preloadedWorld ?? new World();
            _preloadedWorld = null;
            
        }

        /// <summary>
        /// 注册默认系统。
        /// </summary>
        private void Start()
        {
        }

        /// <summary>
        /// 每帧驱动 ECS 世界更新。
        /// </summary>
        private void Update()
        {
            _world?.Update();
        }

        /// <summary>
        /// 清理 World 引用。
        /// </summary>
        private void OnDestroy()
        {
            _world?.Dispose();
            _world = null;
        }

        /// <summary>
        /// 创建并注册内置系统，注册顺序决定主线程系统的执行顺序。
        /// </summary>
        private void RegisterSystems()
        {
            _transformSystemGroup = new TransformSystemGroup();
            _physicsSystem = new PhysicsSystem();

            _world.AddSystem(_physicsSystem);
            _world.AddSystem(_transformSystemGroup);
        }

        /// <summary>
        /// 获取变换系统组，用于外部注册渲染资源。
        /// </summary>
        public TransformSystemGroup GetTransformSystemGroup() => _transformSystemGroup;

        /// <summary>
        /// 获取物理系统，用于创建碰撞体资源和执行物理查询。
        /// </summary>
        public PhysicsSystem GetPhysicsSystem() => _physicsSystem;

        /// <summary>
        /// 获取当前 ECS 世界实例。
        /// </summary>
        public World GetWorld()
        {
            return _world;
        }

        /// <summary>
        /// 当前启用的全局 Runner 实例。
        /// </summary>
        public static ECSRunner Instance { get; private set; }

        /// <summary>
        /// 组件启用时登记单例引用。
        /// </summary>
        private void OnEnable()
        {
            Instance = this;
        }

        /// <summary>
        /// 组件禁用时释放单例引用。
        /// </summary>
        private void OnDisable()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
