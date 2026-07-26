using UnityEngine.Scripting;

// 文件概述：定义系统编译生成阶段的扩展接口。
namespace qwq
{
    /// <summary>
    /// 编译生成系统扩展接口，用于补充系统创建阶段的生成代码入口。
    /// </summary>
    [RequireImplementors]
    public interface ISystemCompilerGenerated
    {
        /// <summary>
        /// 编译生成的系统创建回调。
        /// </summary>
        [RequiredMember]
        void OnCreateForCompiler(ref SystemState state);
    }
}
