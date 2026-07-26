using System;
using System.Runtime.InteropServices;
using UnityEngine.Scripting;

// 文件概述：定义 ECS 系统生命周期接口和调用委托。
namespace qwq
{
    /// <summary>
    /// ECS 系统接口，定义系统生命周期和线程执行约束。
    /// </summary>
    public interface ISystem
    {
        /// <summary>
        /// 是否必须在 Unity 主线程执行更新逻辑。
        /// </summary>
        bool RunOnMainThread => false;

        /// <summary>
        /// 系统创建时调用，用于初始化状态或资源。
        /// </summary>
        [RequiredMember]
        void OnCreate(ref SystemState state) { }

        /// <summary>
        /// 系统销毁时调用，用于释放资源。
        /// </summary>
        [RequiredMember]
        void OnDestroy(ref SystemState state) { }

        /// <summary>
        /// 系统每帧更新时调用。
        /// </summary>
        [RequiredMember]
        void OnUpdate(ref SystemState state) { }

        /// <summary>
        /// 提供给编译生成或非托管调用桥接使用的系统委托定义。
        /// </summary>
        public static class SystemBaseDelegates
        {
            /// <summary>
            /// Cdecl 调用约定的系统函数指针委托。
            /// </summary>
            [Preserve]
            [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
            public delegate void Function(IntPtr systemPtr, IntPtr state);
        }
    }
}
