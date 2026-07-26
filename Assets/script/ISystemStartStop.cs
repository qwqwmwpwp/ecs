using UnityEngine.Scripting;

namespace qwq
{
    [RequireImplementors]
    public interface ISystemStartStop
    {
        [RequiredMember]
        void OnStartRunning(ref SystemState state);

        [RequiredMember]
        void OnStopRunning(ref SystemState state);
    }
}
