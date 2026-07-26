using UnityEngine.Scripting;

namespace qwq
{
    [RequireImplementors]
    public interface ISystemCompilerGenerated
    {
        [RequiredMember]
        void OnCreateForCompiler(ref SystemState state);
    }
}
