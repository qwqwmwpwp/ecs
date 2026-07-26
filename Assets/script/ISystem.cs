using System;
using System.Runtime.InteropServices;
using UnityEngine.Scripting;

namespace qwq
{
    public interface ISystem
    {
        bool RunOnMainThread => false;

        [RequiredMember]
        void OnCreate(ref SystemState state) { }

        [RequiredMember]
        void OnDestroy(ref SystemState state) { }

        [RequiredMember]
        void OnUpdate(ref SystemState state) { }

        public static class SystemBaseDelegates
        {
            [Preserve]
            [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
            public delegate void Function(IntPtr systemPtr, IntPtr state);
        }
    }
}
