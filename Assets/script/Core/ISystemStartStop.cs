using UnityEngine.Scripting;

// 文件概述：定义系统开始和停止运行的生命周期接口。
namespace qwq
{
    /// <summary>
    /// 系统运行状态回调接口，用于处理启停阶段逻辑。
    /// </summary>
    [RequireImplementors]
    public interface ISystemStartStop
    {
        /// <summary>
        /// 系统开始运行时调用。
        /// </summary>
        [RequiredMember]
        void OnStartRunning(ref SystemState state);

        /// <summary>
        /// 系统停止运行时调用。
        /// </summary>
        [RequiredMember]
        void OnStopRunning(ref SystemState state);
    }
}
