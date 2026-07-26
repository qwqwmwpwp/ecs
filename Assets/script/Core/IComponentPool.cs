// 文件概述：定义组件池的非泛型移除接口。
namespace qwq
{
    /// <summary>
    /// 非泛型组件池接口，用于 World 在不知道组件类型时统一移除实体组件。
    /// </summary>
    public interface IComponentPool
    {
        /// <summary>
        /// 从组件池中移除指定实体的组件。
        /// </summary>
        void RemoveComponent(Entity entity);
    }
}
