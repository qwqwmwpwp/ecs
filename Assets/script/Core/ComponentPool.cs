using System;
using System.Collections.Generic;
using System.Threading;

// 文件概述：实现按组件类型分块存储的泛型组件池。
namespace qwq
{
    /// <summary>
    /// 泛型组件池，按组件类型独立存储实体组件，并提供 O(1) 级别的增删查入口。
    /// </summary>
    /// <typeparam name="T">组件结构体类型。</typeparam>
    public class ComponentPool<T> : IComponentPool where T : struct
    {
        // 分块存储的组件数据，避免单个数组频繁扩容造成大块拷贝。
        private List<Tile<T>> _tiles = new List<Tile<T>>();
        // 可复用槽位队列，保存已释放的 tile/slot 位置。
        private Queue<(int tileIdx, int slotIdx)> _freeSlots = new Queue<(int, int)>();
        // 实体索引到组件槽位的映射，用于快速定位组件数据。
        private List<(int tileIdx, int slotIdx)> _entityToSlot = new List<(int, int)>();
        // 标记指定实体索引是否拥有该类型组件。
        private List<bool> _hasComponent = new List<bool>();
        // 结构版本号，用于遍历期间检测集合被修改的情况。
        private int _version;

        /// <summary>
        /// 为实体添加或覆盖组件数据。
        /// </summary>
        public void AddComponent(Entity entity, T component)
        {
            Interlocked.Increment(ref _version);
            int index = entity.Index;

            // 按实体索引扩展映射表，保证后续可直接按 index 访问。
            while (_hasComponent.Count <= index)
            {
                _hasComponent.Add(false);
                _entityToSlot.Add((-1, -1));
            }

            if (_hasComponent[index])
            {
                var (tileIdx, slotIdx) = _entityToSlot[index];
                _tiles[tileIdx].Data[slotIdx] = component;
                return;
            }

            var (newTileIdx, newSlotIdx) = AllocSlot();
            _tiles[newTileIdx].Data[newSlotIdx] = component;
            _entityToSlot[index] = (newTileIdx, newSlotIdx);
            _hasComponent[index] = true;
            _tiles[newTileIdx].EntityIndices[newSlotIdx] = index;
        }

        /// <summary>
        /// 获取实体组件的引用，允许调用方直接修改结构体组件。
        /// </summary>
        public ref T GetComponent(Entity entity)
        {
            int index = entity.Index;
            if (index < 0 || index >= _entityToSlot.Count)
                throw new ArgumentException($"Entity index {index} out of range.");

            var (tileIdx, slotIdx) = _entityToSlot[index];

            if (tileIdx < 0 || !_hasComponent[index])
                throw new InvalidOperationException($"Entity {entity} does not have component {typeof(T)}.");

            return ref _tiles[tileIdx].Data[slotIdx];
        }

        /// <summary>
        /// 判断实体是否拥有当前组件类型。
        /// </summary>
        public bool HasComponent(Entity entity)
        {
            int index = entity.Index;
            return index < _hasComponent.Count && _hasComponent[index];
        }

        /// <summary>
        /// 移除实体上的当前组件，并保持 Tile 内数据紧凑。
        /// </summary>
        public void RemoveComponent(Entity entity)
        {
            Interlocked.Increment(ref _version);
            int index = entity.Index;
            if (index < _hasComponent.Count && _hasComponent[index])
            {
                var (tileIdx, slotIdx) = _entityToSlot[index];
                var tile = _tiles[tileIdx];

                int lastSlot = tile.Used - 1;
                if (slotIdx != lastSlot)
                {
                    // 用最后一个有效槽位覆盖被删除槽位，避免 Tile 中间产生空洞。
                    tile.Data[slotIdx] = tile.Data[lastSlot];
                    tile.EntityIndices[slotIdx] = tile.EntityIndices[lastSlot];
                    int movedEntityIndex = tile.EntityIndices[slotIdx];
                    _entityToSlot[movedEntityIndex] = (tileIdx, slotIdx);
                }

                tile.Used--;
                _hasComponent[index] = false;
                tile.Data[lastSlot] = default;
                tile.EntityIndices[lastSlot] = -1;
            }
        }

        /// <summary>
        /// 遍历所有组件，并以引用形式传递给回调。
        /// </summary>
        public void ForEach(RefEntityAction<T> action)
        {
            int snapshotVersion = _version;
            for (int ti = 0; ti < _tiles.Count; ti++)
            {
                if (_version != snapshotVersion)
                    throw new InvalidOperationException("Collection modified during enumeration");

                var tile = _tiles[ti];
                int used = tile.Used;
                for (int s = 0; s < used; s++)
                {
                    int entityIdx = tile.EntityIndices[s];
                    if (entityIdx >= 0)
                    {
                        action(entityIdx, ref tile.Data[s]);
                    }
                }
            }
        }

        /// <summary>
        /// 获取当前组件池内所有组件快照。
        /// </summary>
        public (int entityIndex, T component)[] GetAll()
        {
            int snapshotVersion = _version;
            var result = new List<(int, T)>();
            for (int i = 0; i < _hasComponent.Count; i++)
            {
                if (_version != snapshotVersion)
                    throw new InvalidOperationException("Collection modified during enumeration");

                if (_hasComponent[i])
                {
                    var (tileIdx, slotIdx) = _entityToSlot[i];
                    result.Add((i, _tiles[tileIdx].Data[slotIdx]));
                }
            }
            if (_version != snapshotVersion)
                throw new InvalidOperationException("Collection modified during enumeration");

            return result.ToArray();
        }

        /// <summary>
        /// 清空组件池内全部数据和索引映射。
        /// </summary>
        public void Clear()
        {
            Interlocked.Increment(ref _version);
            _tiles.Clear();
            _entityToSlot.Clear();
            _hasComponent.Clear();
            _freeSlots.Clear();
        }

        /// <summary>
        /// 分配一个可写槽位，优先复用空槽，再使用现有 Tile，最后创建新 Tile。
        /// </summary>
        private (int tileIdx, int slotIdx) AllocSlot()
        {
            if (_freeSlots.Count > 0)
                return _freeSlots.Dequeue();

            for (int i = 0; i < _tiles.Count; i++)
            {
                if (_tiles[i].Used < Tile<T>.TILE_SIZE)
                {
                    int slot = _tiles[i].Used++;
                    return (i, slot);
                }
            }

            var tile = new Tile<T>();
            _tiles.Add(tile);
            int slotIdx = tile.Used++;
            return (_tiles.Count - 1, slotIdx);
        }

        /// <summary>
        /// 非泛型组件池接口入口，用于 World 销毁实体时统一移除组件。
        /// </summary>
        void IComponentPool.RemoveComponent(Entity entity)
        {
            RemoveComponent(entity);
        }
    }
}
