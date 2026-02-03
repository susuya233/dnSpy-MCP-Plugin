using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using dnSpy.Contracts.Settings.Dialog;


namespace AICodeAnnotator.Settings
{
    /// <summary>
    /// AI 设置页面提供者
    /// </summary>
    [Export(typeof(IAppSettingsPageProvider))]
    sealed class AISettingsPageProvider : IAppSettingsPageProvider
    {
        public IEnumerable<AppSettingsPage> Create()
        {
            yield return new AISettingsPage();
        }
    }

    /// <summary>
    /// AI 设置页面
    /// </summary>
    sealed class AISettingsPage : AppSettingsPage
    {
        private AISettingsPageContent? _content;

        public override Guid Guid => new Guid("A1B2C3D4-E5F6-7890-ABCD-EF1234567890");
        public override double Order => 9999;
        public override string Title => "AI Code Annotator";
        public override object? UIObject => _content ??= new AISettingsPageContent();

        public override void OnApply()
        {
            _content?.ApplySettings();
        }

        public override void OnClosed()
        {
        }
    }

    /// <summary>
    /// AI 设置页面内容 (WPF UserControl)
    /// </summary>
    sealed class AISettingsPageContent : StackPanel
    {
        private readonly TextBox _apiUrlTextBox;
        private readonly TextBox _apiKeyTextBox;
        private readonly TextBox _modelNameTextBox;
        private readonly TextBlock _testResultText;

        public AISettingsPageContent()
        {
            Margin = new Thickness(10);
            
            var settings = AISettings.Instance;

            // API URL
            Children.Add(new TextBlock
            {
                Text = "API URL:",
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 5)
            });
            _apiUrlTextBox = new TextBox
            {
                Text = settings.ApiUrl,
                Margin = new Thickness(0, 0, 0, 15),
                Width = 450,
                HorizontalAlignment = HorizontalAlignment.Left
            };
            Children.Add(_apiUrlTextBox);

            // API Key
            Children.Add(new TextBlock
            {
                Text = "API Key (可选):",
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 5)
            });
            _apiKeyTextBox = new TextBox
            {
                Text = settings.ApiKey,
                Margin = new Thickness(0, 0, 0, 15),
                Width = 450,
                HorizontalAlignment = HorizontalAlignment.Left
            };
            Children.Add(_apiKeyTextBox);

            // Model Name
            Children.Add(new TextBlock
            {
                Text = "模型名称:",
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 5)
            });
            _modelNameTextBox = new TextBox
            {
                Text = settings.ModelName,
                Margin = new Thickness(0, 0, 0, 15),
                Width = 450,
                HorizontalAlignment = HorizontalAlignment.Left
            };
            Children.Add(_modelNameTextBox);

            // Test Connection Button
            var testPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 15) };
            var testButton = new Button
            {
                Content = "测试连接",
                Padding = new Thickness(15, 5, 15, 5),
                Margin = new Thickness(0, 0, 10, 0)
            };
            testButton.Click += TestButton_Click;
            testPanel.Children.Add(testButton);

            _testResultText = new TextBlock
            {
                VerticalAlignment = VerticalAlignment.Center,
                Text = ""
            };
            testPanel.Children.Add(_testResultText);
            Children.Add(testPanel);

            // Help text
            Children.Add(new TextBlock
            {
                Text = "提示: 如果使用 Ollama，默认 URL 为 http://localhost:11434/v1/chat/completions",
                FontStyle = FontStyles.Italic,
                Foreground = System.Windows.Media.Brushes.Gray,
                TextWrapping = TextWrapping.Wrap
            });
        }

        private async void TestButton_Click(object sender, RoutedEventArgs e)
        {
            _testResultText.Text = "正在测试...";
            _testResultText.Foreground = System.Windows.Media.Brushes.Orange;

            try
            {
                using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
                
                var apiUrl = _apiUrlTextBox.Text.Trim();
                var apiKey = _apiKeyTextBox.Text.Trim();
                var modelName = _modelNameTextBox.Text.Trim();

                if (string.IsNullOrEmpty(apiUrl))
                {
                    _testResultText.Text = "❌ 请输入 API URL";
                    _testResultText.Foreground = System.Windows.Media.Brushes.Red;
                    return;
                }

                // 构造简单的测试请求
                var request = new
                {
                    model = modelName,
                    messages = new[]
                    {
                        new { role = "user", content = "Hi" }
                    },
                    max_tokens = 10
                };

                var json = JsonSerializer.Serialize(request);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                if (!string.IsNullOrEmpty(apiKey))
                {
                    client.DefaultRequestHeaders.Authorization = 
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
                }

                var response = await client.PostAsync(apiUrl, content);
                
                if (response.IsSuccessStatusCode)
                {
                    _testResultText.Text = "✓ 连接成功！AI 服务可用";
                    _testResultText.Foreground = System.Windows.Media.Brushes.Green;
                }
                else
                {
                    var errorBody = await response.Content.ReadAsStringAsync();
                    _testResultText.Text = $"❌ API 错误: {response.StatusCode}";
                    _testResultText.Foreground = System.Windows.Media.Brushes.Red;
                }
            }
            catch (HttpRequestException ex)
            {
                _testResultText.Text = $"❌ 网络错误: {ex.Message}";
                _testResultText.Foreground = System.Windows.Media.Brushes.Red;
            }
            catch (TaskCanceledException)
            {
                _testResultText.Text = "❌ 连接超时，请检查服务是否运行";
                _testResultText.Foreground = System.Windows.Media.Brushes.Red;
            }
            catch (Exception ex)
            {
                _testResultText.Text = $"❌ 错误: {ex.Message}";
                _testResultText.Foreground = System.Windows.Media.Brushes.Red;
            }
        }

        public void ApplySettings()
        {
            var settings = new AISettings
            {
                ApiUrl = _apiUrlTextBox.Text,
                ApiKey = _apiKeyTextBox.Text,
                ModelName = _modelNameTextBox.Text
            };
            settings.Save();
        }
    }
}
