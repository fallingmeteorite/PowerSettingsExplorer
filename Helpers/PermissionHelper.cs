using System;
using System.Security.Principal;

namespace PowerSettingsExplorer
{
    /// <summary>
    /// 权限相关的辅助方法。
    /// </summary>
    internal static class PermissionHelper
    {
        /// <summary>
        /// 判断当前进程是否以管理员身份运行。
        /// 通过获取当前 Windows 身份标识，并检查其是否属于管理员角色来判断。
        /// 若发生异常（例如无法获取身份信息），则返回 false。
        /// </summary>
        /// <returns>如果当前进程以管理员身份运行则返回 true，否则返回 false。</returns>
        public static bool IsAdministrator()
        {
            try
            {
                // 获取当前 Windows 身份标识，使用 using 确保资源被正确释放
                using var identity = WindowsIdentity.GetCurrent();
                // 基于当前身份标识创建 Windows 主体对象
                var principal = new WindowsPrincipal(identity);
                // 检查当前主体是否属于管理员角色
                return principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch
            {
                // 发生异常时视为非管理员身份
                return false;
            }
        }
    }
}