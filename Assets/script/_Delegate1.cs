namespace qwq
{
    public delegate void RefEntityAction<T>(int entityIndex, ref T component);
    public delegate void RefAction<T1, T2>(T1 arg1, ref T2 arg2);
    public delegate void RefEntityByIndex<T>(int entityIndex, ref T component);
}
