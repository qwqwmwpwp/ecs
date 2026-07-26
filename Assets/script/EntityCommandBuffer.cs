using System.Collections.Concurrent;

namespace qwq
{
    public class EntityCommandBuffer
    {
        // 关键修改：使用线程安全的 ConcurrentQueue
        private ConcurrentQueue<EntityCommand> _commands = new ConcurrentQueue<EntityCommand>();

        public CreateEntityCommand CreateEntity()
        {
            var cmd = new CreateEntityCommand { Type = EntityCommandType.CreateEntity };
            _commands.Enqueue(cmd);
            return cmd;
        }

        public void DestroyEntity(Entity entity)
        {
            _commands.Enqueue(new DestroyEntityCommand
            {
                Type = EntityCommandType.DestroyEntity,
                Entity = entity
            });
        }

        public void AddComponent<T>(Entity entity, T component) where T : struct
        {
            _commands.Enqueue(new AddComponentCommand<T>
            {
                Type = EntityCommandType.AddComponent,
                Entity = entity,
                Component = component
            });
        }

        public void RemoveComponent<T>(Entity entity) where T : struct
        {
            _commands.Enqueue(new RemoveComponentCommand<T>
            {
                Type = EntityCommandType.RemoveComponent,
                Entity = entity
            });
        }

        public void Playback(World world)
        {
            while (_commands.TryDequeue(out var cmd))
                cmd.Playback(world);
        }

        public int Count => _commands.Count;
        public bool IsEmpty => _commands.IsEmpty;
    }
}