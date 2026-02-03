using System;
using System.Text.Json;

namespace AICodeAnnotator.Settings
{
    /// <summary>
    /// AI 服务配置
    /// </summary>
    public class AISettings
    {
        private static string GetConfigFilePath()
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return System.IO.Path.Combine(appData, "dnSpy", "AICodeAnnotator.json");
        }

        /// <summary>
        /// AI API URL (例如: http://localhost:11434/v1/chat/completions)
        /// </summary>
        public string ApiUrl { get; set; } = "http://localhost:11434/v1/chat/completions";

        /// <summary>
        /// API Key (可选，用于需要认证的服务)
        /// </summary>
        public string ApiKey { get; set; } = "";

        /// <summary>
        /// 模型名称 (例如: qwen2.5-coder, deepseek-coder)
        /// </summary>
        public string ModelName { get; set; } = "qwen2.5-coder";

        /// <summary>
        /// 单例实例
        /// </summary>
        private static AISettings? _instance;
        public static AISettings Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Load();
                }
                return _instance;
            }
        }

        /// <summary>
        /// 从文件加载配置
        /// </summary>
        public static AISettings Load()
        {
            try
            {
                var configPath = GetConfigFilePath();
                if (System.IO.File.Exists(configPath))
                {
                    var json = System.IO.File.ReadAllText(configPath);
                    var settings = JsonSerializer.Deserialize<AISettings>(json);
                    if (settings != null)
                    {
                        return settings;
                    }
                }
            }
            catch
            {
                // 忽略加载错误，使用默认值
            }
            return new AISettings();
        }

        /// <summary>
        /// 保存配置到文件
        /// </summary>
        public void Save()
        {
            try
            {
                var configPath = GetConfigFilePath();
                var directory = System.IO.Path.GetDirectoryName(configPath);
                if (!string.IsNullOrEmpty(directory) && !System.IO.Directory.Exists(directory))
                {
                    System.IO.Directory.CreateDirectory(directory);
                }

                var json = JsonSerializer.Serialize(this, new JsonSerializerOptions
                {
                    WriteIndented = true
                });
                System.IO.File.WriteAllText(configPath, json);
                _instance = this;
            }
            catch
            {
                // 忽略保存错误
            }
        }
    }
}
