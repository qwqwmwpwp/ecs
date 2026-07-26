namespace qwq
{
    internal class Tile<T>
    {
        public const int TILE_SIZE = 128;

        public T[] Data = new T[TILE_SIZE];
        public int[] EntityIndices = new int[TILE_SIZE];
        public int Used = 0;
    }
}
