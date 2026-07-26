using System;
using System.Collections.Generic;
using System.Threading;

// 文件概述：管理实体生命周期、索引复用和版本校验。
namespace qwq
{
    /// <summary>
    /// 实体生命周期管理器，负责创建、销毁、复用实体索引并维护版本号。
    /// </summary>
    public class EntityManager
    {
        // 实体元数据表，索引即 Entity.Index。
        private List<EntityData> _entities = new List<EntityData>();
        // 可复用实体索引队列，销毁实体后回收索引。
        private Queue<int> _freeIndices = new Queue<int>();
        // 新实体初始版本号递增源。
        private int _nextVersion = 1;
        // 实体集合结构版本，用于遍历期间检测修改。
        private int _version;

        /// <summary>
        /// 创建实体；优先复用已销毁实体的索引，并递增版本避免旧引用误用。
        /// </summary>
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

        /// <summary>
        /// 销毁实体并回收其索引。
        /// </summary>
        public void Destroy(Entity entity)
        {
            Interlocked.Increment(ref _version);
            if (!IsAlive(entity)) return;

            EntityData data = _entities[entity.Index];
            data.IsAlive = false;
            _entities[entity.Index] = data;

            _freeIndices.Enqueue(entity.Index);
        }

        /// <summary>
        /// 判断实体是否仍然存活且版本匹配。
        /// </summary>
        public bool IsAlive(Entity entity)
        {
            if (entity.IsNull || entity.Index >= _entities.Count)
                return false;

            EntityData data = _entities[entity.Index];
            return data.IsAlive && data.Version == entity.Version;
        }

        /// <summary>
        /// 获取所有存活实体快照。
        /// </summary>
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

        /// <summary>
        /// 获取指定索引当前版本，不存在时返回 -1。
        /// </summary>
        public int GetVersion(int index)
        {
            if (index < 0 || index >= _entities.Count)
                return -1;
            return _entities[index].Version;
        }

        /// <summary>
        /// 根据实体索引查询存活信息，供组件池快照重建 Entity 使用。
        /// </summary>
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
