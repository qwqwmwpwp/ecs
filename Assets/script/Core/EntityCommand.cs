// 文件概述：定义实体结构变化命令及其回放实现。
namespace qwq
{
    /// <summary>
    /// 实体结构变化命令类型。
    /// </summary>
    public enum EntityCommandType
    {
        /// <summary>创建实体。</summary>
        CreateEntity,
        /// <summary>销毁实体。</summary>
        DestroyEntity,
        /// <summary>添加组件。</summary>
        AddComponent,
        /// <summary>移除组件。</summary>
        RemoveComponent
    }

    /// <summary>
    /// 实体命令基类，封装延迟执行的结构变化操作。
    /// </summary>
    public abstract class EntityCommand
    {
        /// <summary>命令类型。</summary>
        public EntityCommandType Type;
        /// <summary>在指定 World 中执行命令。</summary>
        public abstract void Playback(World world);
    }

    /// <summary>
    /// 创建实体命令，回放后 Result 保存新实体。
    /// </summary>
    public sealed class CreateEntityCommand : EntityCommand
    {
        /// <summary>命令回放后创建出的实体。</summary>
        public Entity Result;
        public override void Playback(World world)
        {
            Result = world.CreateEntity();
        }
    }

    /// <summary>
    /// 销毁实体命令。
    /// </summary>
    public sealed class DestroyEntityCommand : EntityCommand
    {
        /// <summary>待销毁实体。</summary>
        public Entity Entity;
        public override void Playback(World world)
        {
            world.DestroyEntity(Entity);
        }
    }

    /// <summary>
    /// 添加组件命令。
    /// </summary>
    public sealed class AddComponentCommand<T> : EntityCommand where T : struct
    {
        /// <summary>目标实体。</summary>
        public Entity Entity;
        /// <summary>待添加组件数据。</summary>
        public T Component;
        public override void Playback(World world)
        {
            world.AddComponent(Entity, Component);
        }
    }

    /// <summary>
    /// 移除组件命令。
    /// </summary>
    public sealed class RemoveComponentCommand<T> : EntityCommand where T : struct
    {
        /// <summary>目标实体。</summary>
        public Entity Entity;
        public override void Playback(World world)
        {
            world.RemoveComponent<T>(Entity);
        }
    }
}
