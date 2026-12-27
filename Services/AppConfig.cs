using System.IO;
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
        private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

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
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
                File.WriteAllText(FilePath,
                    JsonSerializer.Serialize(cfg, Options),
                    new System.Text.UTF8Encoding(false));
            }
            catch { /* 无写权限（如安装在 Program Files）时静默忽略 */ }
        }
    }
}