namespace qwq
{
    // 实体命令类型枚举
    public enum EntityCommandType
    {
        CreateEntity,
        DestroyEntity,
        AddComponent,
        RemoveComponent
    }

    // 命令基类，用于延迟执行实体结构变化
    public abstract class EntityCommand
    {
        public EntityCommandType Type;
        public abstract void Playback(World world);
    }

    // 创建实体命令，执行后 Result 保存新实体
    public sealed class CreateEntityCommand : EntityCommand
    {
        public Entity Result;
        public override void Playback(World world)
        {
            Result = world.CreateEntity();
        }
    }

    // 销毁实体命令
    public sealed class DestroyEntityCommand : EntityCommand
    {
        public Entity Entity;
        public override void Playback(World world)
        {
            world.DestroyEntity(Entity);
        }
    }

    // 添加组件命令
    public sealed class AddComponentCommand<T> : EntityCommand where T : struct
    {
        public Entity Entity;
        public T Component;
        public override void Playback(World world)
        {
            world.AddComponent(Entity, Component);
        }
    }

    // 移除组件命令
    public sealed class RemoveComponentCommand<T> : EntityCommand where T : struct
    {
        public Entity Entity;
        public override void Playback(World world)
        {
            world.RemoveComponent<T>(Entity);
        }
    }
}
