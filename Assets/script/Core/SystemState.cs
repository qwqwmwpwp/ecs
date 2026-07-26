// 文件概述：定义系统生命周期回调使用的运行时上下文。
namespace qwq
{
    /// <summary>
    /// 系统运行时上下文，向系统生命周期回调传递 World 和命令缓冲区。
    /// </summary>
    public struct SystemState
    {
        /// <summary>系统所属的 ECS 世界。</summary>
        public World World;
        /// <summary>用于延迟提交实体结构变化的命令缓冲区。</summary>
        public EntityCommandBuffer CommandBuffer;
    }
}
