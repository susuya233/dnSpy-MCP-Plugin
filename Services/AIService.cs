using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using AICodeAnnotator.Settings;

namespace AICodeAnnotator.Services
{
    public class AIService
    {
        private static readonly HttpClient _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromMinutes(3)
        };

        private static readonly StringBuilder _logBuffer = new StringBuilder();
        public static string GetLog() => _logBuffer.ToString();

        private static void Log(string message)
        {
            var timestamp = DateTime.Now.ToString("HH:mm:ss");
            _logBuffer.AppendLine($"[{timestamp}] {message}");
        }

        public static async Task<string> AnnotateCodeAsync(string code)
        {
            _logBuffer.Clear();
            var settings = AISettings.Instance;

            Log($"API: {settings.ApiUrl}");
            Log($"模型: {settings.ModelName}");

            if (string.IsNullOrWhiteSpace(settings.ApiUrl))
            {
                return "错误: 请先在设置中配置 API URL";
            }

            // 改进的 prompt - 要求输出更简洁的格式
            var systemPrompt = @"你是代码分析专家。分析代码并用简洁的中文解释每行的作用。

输出格式要求：
- 每行代码保持原样
- 在需要解释的代码行末尾添加 // 注释
- 注释要简短，不超过30个字
- 空行、单独的大括号 { } 不需要注释
- 变量声明说明用途
- 方法调用说明作用
- 条件语句说明判断逻辑";

            var request = new ChatRequest
            {
                Model = settings.ModelName,
                Messages = new[]
                {
                    new ChatMessage { Role = "system", Content = systemPrompt },
                    new ChatMessage { Role = "user", Content = code }
                },
                Temperature = 0.2,
                MaxTokens = 4096
            };

            try
            {
                var requestJson = JsonSerializer.Serialize(request);
                var content = new StringContent(requestJson, Encoding.UTF8, "application/json");

                if (!string.IsNullOrWhiteSpace(settings.ApiKey))
                {
                    _httpClient.DefaultRequestHeaders.Authorization = 
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", settings.ApiKey);
                }

                Log("发送请求...");
                var response = await _httpClient.PostAsync(settings.ApiUrl, content);
                Log($"响应: {response.StatusCode}");

                var responseBody = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return $"API 错误 ({response.StatusCode})\n\n{responseBody}";
                }

                var chatResponse = JsonSerializer.Deserialize<ChatResponse>(responseBody);
                if (chatResponse?.Choices != null && chatResponse.Choices.Length > 0)
                {
                    var result = chatResponse.Choices[0].Message?.Content ?? "";
                    Log($"成功，长度: {result.Length}");
                    
                    // 清理结果 - 移除 markdown 代码块标记
                    result = CleanResult(result);
                    return result;
                }

                return "AI 返回空响应";
            }
            catch (TaskCanceledException)
            {
                return "请求超时，请检查 AI 服务";
            }
            catch (HttpRequestException ex)
            {
                return $"网络错误: {ex.Message}";
            }
            catch (Exception ex)
            {
                return $"错误: {ex.Message}";
            }
        }

        private static string CleanResult(string result)
        {
            // 移除 markdown 代码块
            result = result.Trim();
            if (result.StartsWith("```"))
            {
                var firstNewline = result.IndexOf('\n');
                if (firstNewline > 0)
                    result = result.Substring(firstNewline + 1);
            }
            if (result.EndsWith("```"))
            {
                result = result.Substring(0, result.Length - 3);
            }
            return result.Trim();
        }
    }

    #region API Models
    public class ChatRequest
    {
        [JsonPropertyName("model")]
        public string Model { get; set; } = "";

        [JsonPropertyName("messages")]
        public ChatMessage[] Messages { get; set; } = Array.Empty<ChatMessage>();

        [JsonPropertyName("temperature")]
        public double Temperature { get; set; } = 0.7;

        [JsonPropertyName("max_tokens")]
        public int MaxTokens { get; set; } = 2048;
    }

    public class ChatMessage
    {
        [JsonPropertyName("role")]
        public string Role { get; set; } = "";

        [JsonPropertyName("content")]
        public string Content { get; set; } = "";
    }

    public class ChatResponse
    {
        [JsonPropertyName("choices")]
        public ChatChoice[]? Choices { get; set; }
    }

    public class ChatChoice
    {
        [JsonPropertyName("message")]
        public ChatMessage? Message { get; set; }
    }
    #endregion
}
