using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace qwq
{
    public class World
    {
        private Dictionary<Type, IComponentPool> _pools = new Dictionary<Type, IComponentPool>();
        private List<SystemEntry> _systems = new List<SystemEntry>();
        private EntityManager _entityManager;
        internal EntityManager EntityManager => _entityManager;
        private volatile bool _isUpdating;

        private sealed class SystemEntry
        {
            public ISystem System;
            public SystemState State;
        }

        public World()
        {
            _entityManager = new EntityManager();
        }

        public Entity CreateEntity()
        {
            CheckNotUpdating(nameof(CreateEntity));
            return _entityManager.Create();
        }

        public void DestroyEntity(Entity entity)
        {
            CheckNotUpdating(nameof(DestroyEntity));
            foreach (var pool in _pools.Values)
                pool.RemoveComponent(entity);
            _entityManager.Destroy(entity);
        }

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

        public void AddComponent<T>(Entity entity, T component) where T : struct
        {
            CheckNotUpdating(nameof(AddComponent));
            GetOrCreatePool<T>().AddComponent(entity, component);
        }

        public ref T GetComponent<T>(Entity entity) where T : struct
        {
            var pool = GetPool<T>();
            if (pool == null)
                throw new InvalidOperationException($"No pool exists for component type {typeof(T).Name}");
            return ref pool.GetComponent(entity);
        }

        public bool HasComponent<T>(Entity entity) where T : struct
        {
            var pool = GetPool<T>();
            return pool != null && pool.HasComponent(entity);
        }

        public void RemoveComponent<T>(Entity entity) where T : struct
        {
            CheckNotUpdating(nameof(RemoveComponent));
            GetPool<T>()?.RemoveComponent(entity);
        }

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

            foreach (var entry in _systems)
            {
                entry.State.CommandBuffer.Playback(this);
            }
        }

        private ComponentPool<T> GetPool<T>() where T : struct
        {
            if (_pools.TryGetValue(typeof(T), out var pool))
                return pool as ComponentPool<T>;
            return null;
        }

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
