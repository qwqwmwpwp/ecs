using System;
using System.Collections.Generic;
using System.Threading;

namespace qwq
{
    public class ComponentPool<T> : IComponentPool where T : struct
    {
        private List<Tile<T>> _tiles = new List<Tile<T>>();
        private Queue<(int tileIdx, int slotIdx)> _freeSlots = new Queue<(int, int)>();
        private List<(int tileIdx, int slotIdx)> _entityToSlot = new List<(int, int)>();
        private List<bool> _hasComponent = new List<bool>();
        private int _version;

        public void AddComponent(Entity entity, T component)
        {
            Interlocked.Increment(ref _version);
            int index = entity.Index;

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

        public bool HasComponent(Entity entity)
        {
            int index = entity.Index;
            return index < _hasComponent.Count && _hasComponent[index];
        }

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

        public void Clear()
        {
            Interlocked.Increment(ref _version);
            _tiles.Clear();
            _entityToSlot.Clear();
            _hasComponent.Clear();
            _freeSlots.Clear();
        }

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

        void IComponentPool.RemoveComponent(Entity entity)
        {
            RemoveComponent(entity);
        }
    }
}
