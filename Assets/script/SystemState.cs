namespace qwq
{
    // 系统运行时上下文，传递给每个系统的生命周期回调
    public struct SystemState
    {
        public World World;
        public EntityCommandBuffer CommandBuffer;
    }
}