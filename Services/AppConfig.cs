using System.IO;
using System.Text;
using System.Text.Json;

namespace PowerSettingsExplorer.Services
{
    /// <summary>用户界面偏好与状态，持久化到程序目录下的 config.json。</summary>
    public class AppConfig
    {
        public bool IsDarkTheme { get; set; }
        public bool ShowHidden { get; set; }
        public string SearchText { get; set; } = "";
        public List<string> Favorites { get; set; } = new();
        public string LastSchemeGuid { get; set; } = "";
        public string LastSettingGuid { get; set; } = "";
        public double WindowWidth { get; set; }
        public double WindowHeight { get; set; }
        public double WindowLeft { get; set; }
        public double WindowTop { get; set; }
        public bool WindowMaximized { get; set; }
    }

    /// <summary>配置文件的读写：位于可执行文件同目录，JSON 缩进便于人工查看。</summary>
    public static class ConfigStore
    {
        // 复用序列化选项，避免每次 Save 都新建实例
        private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

        // 复用 UTF-8 无 BOM 编码实例，避免每次 Save 都分配新对象
        private static readonly UTF8Encoding Utf8NoBom = new(false);

        /// <summary>配置文件路径：软件所在目录（AppContext.BaseDirectory）。</summary>
        public static string FilePath =>
            Path.Combine(AppContext.BaseDirectory, "config.json");

        public static AppConfig Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var cfg = JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(FilePath));
                    if (cfg != null) return cfg;
                }
            }
            catch { /* 损坏或不可读时回退默认值 */ }
            return new AppConfig();
        }

        public static void Save(AppConfig cfg)
        {
            try
            {
                // 仅在目录不存在时创建，避免每次 Save 都调用 CreateDirectory
                var dir = Path.GetDirectoryName(FilePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                File.WriteAllText(FilePath,
                    JsonSerializer.Serialize(cfg, Options),
                    Utf8NoBom);
            }
            catch { /* 无写权限（如安装在 Program Files）时静默忽略 */ }
        }
    }
}