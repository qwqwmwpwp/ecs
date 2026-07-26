using System.Collections.Concurrent;

// 文件概述：提供实体结构变化命令的线程安全缓冲区。
namespace qwq
{
    /// <summary>
    /// 实体命令缓冲区，用于延迟执行创建、销毁和组件增删等结构变化。
    /// </summary>
    public class EntityCommandBuffer
    {
        // 线程安全队列，允许并行系统向同一缓冲区写入命令。
        private ConcurrentQueue<EntityCommand> _commands = new ConcurrentQueue<EntityCommand>();

        /// <summary>
        /// 记录创建实体命令，回放后可从命令对象读取创建结果。
        /// </summary>
        public CreateEntityCommand CreateEntity()
        {
            var cmd = new CreateEntityCommand { Type = EntityCommandType.CreateEntity };
            _commands.Enqueue(cmd);
            return cmd;
        }

        /// <summary>
        /// 记录销毁实体命令。
        /// </summary>
        public void DestroyEntity(Entity entity)
        {
            _commands.Enqueue(new DestroyEntityCommand
            {
                Type = EntityCommandType.DestroyEntity,
                Entity = entity
            });
        }

        /// <summary>
        /// 记录添加组件命令。
        /// </summary>
        public void AddComponent<T>(Entity entity, T component) where T : struct
        {
            _commands.Enqueue(new AddComponentCommand<T>
            {
                Type = EntityCommandType.AddComponent,
                Entity = entity,
                Component = component
            });
        }

        /// <summary>
        /// 记录移除组件命令。
        /// </summary>
        public void RemoveComponent<T>(Entity entity) where T : struct
        {
            _commands.Enqueue(new RemoveComponentCommand<T>
            {
                Type = EntityCommandType.RemoveComponent,
                Entity = entity
            });
        }

        /// <summary>
        /// 按入队顺序执行全部命令，通常在系统更新完成后调用。
        /// </summary>
        public void Playback(World world)
        {
            while (_commands.TryDequeue(out var cmd))
                cmd.Playback(world);
        }

        /// <summary>当前待回放命令数量。</summary>
        public int Count => _commands.Count;
        /// <summary>命令队列是否为空。</summary>
        public bool IsEmpty => _commands.IsEmpty;
    }
}
