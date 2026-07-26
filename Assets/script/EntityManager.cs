using System;
using System.Collections.Generic;
using System.Threading;

namespace qwq
{
    public class EntityManager
    {
        private List<bool> _alive = new List<bool>();
        private Queue<int> _freeIds = new Queue<int>();

        private List<EntityData> _entities = new List<EntityData>();
        private Queue<int> _freeIndices = new Queue<int>();
        private int _nextVersion = 1;
        private int _version;

        public Entity Create()
        {
            Interlocked.Increment(ref _version);
            if (_freeIndices.Count > 0)
            {
                int index = _freeIndices.Dequeue();
                EntityData data = _entities[index];
                data.Version++;
                data.IsAlive = true;
                data.ComponentCount = 0;
                _entities[index] = data;
                return new Entity(index, data.Version);
            }
            else
            {
                int index = _entities.Count;
                _entities.Add(new EntityData
                {
                    Version = _nextVersion++,
                    IsAlive = true,
                    ComponentCount = 0
                });
                return new Entity(index, _entities[index].Version);
            }
        }

        public void Destroy(Entity entity)
        {
            Interlocked.Increment(ref _version);
            if (!IsAlive(entity)) return;

            EntityData data = _entities[entity.Index];
            data.IsAlive = false;
            _entities[entity.Index] = data;

            _freeIndices.Enqueue(entity.Index);
        }

        public bool IsAlive(Entity entity)
        {
            if (entity.IsNull || entity.Index >= _entities.Count)
                return false;

            EntityData data = _entities[entity.Index];
            return data.IsAlive && data.Version == entity.Version;
        }

        public Entity[] GetAllAlive()
        {
            int snapshotVersion = _version;
            var result = new List<Entity>();
            for (int i = 0; i < _entities.Count; i++)
            {
                if (_version != snapshotVersion)
                    throw new InvalidOperationException("Collection modified during enumeration");

                if (_entities[i].IsAlive)
                    result.Add(new Entity(i, _entities[i].Version));
            }
            if (_version != snapshotVersion)
                throw new InvalidOperationException("Collection modified during enumeration");

            return result.ToArray();
        }

        public int GetVersion(int index)
        {
            if (index < 0 || index >= _entities.Count)
                return -1;
            return _entities[index].Version;
        }

        internal bool TryGetAliveInfo(int index, out int version)
        {
            if (index >= 0 && index < _entities.Count && _entities[index].IsAlive)
            {
                version = _entities[index].Version;
                return true;
            }
            version = -1;
            return false;
        }
    }
}
