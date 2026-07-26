// 文件概述：定义组件遍历时使用的引用委托类型。
namespace qwq
{
    /// <summary>
    /// 组件遍历中使用的引用委托集合，支持直接修改结构体组件。
    /// </summary>
    public delegate void RefEntityAction<T>(int entityIndex, ref T component);
    /// <summary>
    /// 带一个普通参数和一个引用参数的通用委托。
    /// </summary>
    public delegate void RefAction<T1, T2>(T1 arg1, ref T2 arg2);
    /// <summary>
    /// 通过实体索引访问组件引用的委托。
    /// </summary>
    public delegate void RefEntityByIndex<T>(int entityIndex, ref T component);
}
