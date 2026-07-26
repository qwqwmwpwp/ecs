// 文件概述：定义组件池使用的固定容量分块存储单元。
namespace qwq
{
    /// <summary>
    /// 组件池分块存储单元，固定容量保存组件和对应实体索引。
    /// </summary>
    internal class Tile<T>
    {
        /// <summary>单个 Tile 可容纳的组件数量。</summary>
        public const int TILE_SIZE = 128;

        /// <summary>组件数据数组。</summary>
        public T[] Data = new T[TILE_SIZE];
        /// <summary>每个槽位对应的实体索引。</summary>
        public int[] EntityIndices = new int[TILE_SIZE];
        /// <summary>当前已使用槽位数量。</summary>
        public int Used = 0;
    }
}
