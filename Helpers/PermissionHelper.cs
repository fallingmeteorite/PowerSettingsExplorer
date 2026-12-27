using System.Security.Principal;

namespace PowerSettingsExplorer
{
    /// <summary>
    /// 权限相关的辅助方法。
    /// </summary>
    internal static class PermissionHelper
    {
        // 缓存管理员权限检查结果，避免重复获取 Windows 身份标识带来的开销
        private static bool? _isAdministratorCache;

        /// <summary>
        /// 判断当前进程是否以管理员身份运行。
        /// 通过获取当前 Windows 身份标识，并检查其是否属于管理员角色来判断。
        /// 若发生异常（例如无法获取身份信息），则返回 false。
        /// 检查结果会被缓存，后续调用直接返回缓存值以提高性能。
        /// </summary>
        /// <returns>如果当前进程以管理员身份运行则返回 true，否则返回 false。</returns>
        public static bool IsAdministrator()
        {
            // 若已有缓存结果则直接返回，避免重复创建身份标识和主体对象
            if (_isAdministratorCache.HasValue)
            {
                return _isAdministratorCache.Value;
            }

            try
            {
                // 获取当前 Windows 身份标识，使用 using 确保资源被正确释放
                using var identity = WindowsIdentity.GetCurrent();
                // 基于当前身份标识创建 Windows 主体对象
                var principal = new WindowsPrincipal(identity);
                // 检查当前主体是否属于管理员角色
                bool result = principal.IsInRole(WindowsBuiltInRole.Administrator);
                // 缓存结果，避免后续调用重复计算
                _isAdministratorCache = result;
                return result;
            }
            catch
            {
                // 发生异常时视为非管理员身份，并缓存该结果
                _isAdministratorCache = false;
                return false;
            }
        }
    }
}