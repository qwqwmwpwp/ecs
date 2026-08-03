using System;
using System.Collections.Generic;
using System.Threading.Tasks;

// 文件概述：提供 ECS 世界容器、组件访问和系统调度能力。
namespace qwq
{
    /// <summary>
    /// ECS 世界容器，负责实体、组件池、系统生命周期和每帧调度。
    /// </summary>
    public class World : IDisposable
    {
        // 组件类型到组件池的映射，每种组件类型拥有独立存储。
        private Dictionary<Type, IComponentPool> _pools = new Dictionary<Type, IComponentPool>();
        // 已注册系统列表，按注册顺序保存主线程系统执行顺序。
        private List<SystemEntry> _systems = new List<SystemEntry>();
        // 实体生命周期管理器。
        private EntityManager _entityManager;
        internal EntityManager EntityManager => _entityManager;
        // 标记系统更新阶段，防止并行更新期间直接修改结构。
        private volatile bool _isUpdating;

        /// <summary>
        /// 系统实例与其运行状态的绑定记录。
        /// </summary>
        private sealed class SystemEntry
        {
            public ISystem System;
            public SystemState State;
        }

        /// <summary>
        /// 创建 ECS 世界并初始化实体管理器。
        /// </summary>
        public World()
        {
            _entityManager = new EntityManager();
        }

        /// <summary>
        /// 创建一个新实体。
        /// </summary>
        public Entity CreateEntity()
        {
            CheckNotUpdating(nameof(CreateEntity));
            return _entityManager.Create();
        }

        /// <summary>
        /// 销毁实体，并从所有组件池中移除其组件。
        /// </summary>
        public void DestroyEntity(Entity entity)
        {
            CheckNotUpdating(nameof(DestroyEntity));
            foreach (var pool in _pools.Values)
                pool.RemoveComponent(entity);
            _entityManager.Destroy(entity);
        }

        /// <summary>
        /// 调试模式下阻止系统并行更新期间发生直接结构修改。
        /// </summary>
        private void CheckNotUpdating(string methodName)
        {
#if DEBUG
            if (_isUpdating)
            {
                throw new InvalidOperationException(
                    $"Cannot call {methodName} during parallel update phase. " +
                    "Use CommandBuffer instead to delay structural changes.");
            }
#endif
        }

        /// <summary>
        /// 为实体添加指定类型组件。
        /// </summary>
        public void AddComponent<T>(Entity entity, T component) where T : struct
        {
            CheckNotUpdating(nameof(AddComponent));
            GetOrCreatePool<T>().AddComponent(entity, component);
        }

        /// <summary>
        /// 获取实体组件引用，可直接修改组件值。
        /// </summary>
        public ref T GetComponent<T>(Entity entity) where T : struct
        {
            var pool = GetPool<T>();
            if (pool == null)
                throw new InvalidOperationException($"No pool exists for component type {typeof(T).Name}");
            return ref pool.GetComponent(entity);
        }

        /// <summary>
        /// 判断实体是否拥有指定类型组件。
        /// </summary>
        public bool HasComponent<T>(Entity entity) where T : struct
        {
            var pool = GetPool<T>();
            return pool != null && pool.HasComponent(entity);
        }

        /// <summary>
        /// 移除实体上的指定类型组件。
        /// </summary>
        public void RemoveComponent<T>(Entity entity) where T : struct
        {
            CheckNotUpdating(nameof(RemoveComponent));
            GetPool<T>()?.RemoveComponent(entity);
        }

        /// <summary>
        /// 注册系统并立即调用其创建回调。
        /// </summary>
        public void AddSystem(ISystem system)
        {
            var entry = new SystemEntry
            {
                System = system,
                State = new SystemState
                {
                    World = this,
                    CommandBuffer = new EntityCommandBuffer()
                }
            };

            _systems.Add(entry);
            system.OnCreate(ref entry.State);
        }

        /// <summary>
        /// 更新所有系统：先并行执行非主线程系统，再按顺序执行主线程系统，最后回放命令缓冲。
        /// </summary>
        public void Update()
        {
            _isUpdating = true;

            Parallel.ForEach(_systems, entry =>
            {
                if (!entry.System.RunOnMainThread)
                    entry.System.OnUpdate(ref entry.State);
            });

            foreach (var entry in _systems)
            {
                if (entry.System.RunOnMainThread)
                    entry.System.OnUpdate(ref entry.State);
            }

            _isUpdating = false;

            // 所有系统更新结束后统一执行结构变化，避免遍历中修改组件集合。
            foreach (var entry in _systems)
            {
                entry.State.CommandBuffer.Playback(this);
            }
        }

        /// <summary>
        /// 按注册逆序销毁系统并释放世界持有的数据。
        /// </summary>
        public void Dispose()
        {
            for (int i = _systems.Count - 1; i >= 0; i--)
            {
                var entry = _systems[i];
                entry.System.OnDestroy(ref entry.State);
            }

            _systems.Clear();
            _pools.Clear();
        }

        /// <summary>
        /// 获取指定类型组件池，不存在时返回 null。
        /// </summary>
        private ComponentPool<T> GetPool<T>() where T : struct
        {
            if (_pools.TryGetValue(typeof(T), out var pool))
                return pool as ComponentPool<T>;
            return null;
        }

        /// <summary>
        /// 获取所有拥有指定组件且仍存活的实体组件快照。
        /// </summary>
        public (Entity entity, T component)[] GetAll<T>() where T : struct
        {
            var pool = GetPool<T>();
            if (pool == null) return Array.Empty<(Entity, T)>();

            var poolData = pool.GetAll();
            var result = new List<(Entity, T)>();
            foreach (var (entityIndex, component) in poolData)
            {
                if (_entityManager.TryGetAliveInfo(entityIndex, out int version))
                {
                    result.Add((new Entity(entityIndex, version), component));
                }
            }
            return result.ToArray();
        }

        /// <summary>
        /// 获取或创建指定类型组件池。
        /// </summary>
        private ComponentPool<T> GetOrCreatePool<T>() where T : struct
        {
            var type = typeof(T);
            if (!_pools.TryGetValue(type, out var pool))
            {
                pool = new ComponentPool<T>();
                _pools[type] = pool;
            }
            return pool as ComponentPool<T>;
        }
    }
}
