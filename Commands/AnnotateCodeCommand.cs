using System;
using System.ComponentModel.Composition;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using dnSpy.Contracts.Documents.Tabs;
using dnSpy.Contracts.Documents.Tabs.DocViewer;
using dnSpy.Contracts.Menus;
using AICodeAnnotator.Services;

namespace AICodeAnnotator.Commands
{
    [ExportMenuItem(Header = "AI 注释选中代码", Group = MenuConstants.GROUP_CTX_DOCVIEWER_EDITOR, Order = 1000)]
    sealed class AnnotateCodeCommand : MenuItemBase
    {
        public override async void Execute(IMenuItemContext context)
        {
            try
            {
                var documentViewer = context.Find<IDocumentViewer>();
                if (documentViewer == null)
                {
                    MessageBox.Show("无法获取当前代码视图", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var textView = documentViewer.TextView;
                
                if (textView.Selection.IsEmpty)
                {
                    MessageBox.Show("请先用鼠标选中要注释的代码", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                var sb = new System.Text.StringBuilder();
                foreach (var span in textView.Selection.SelectedSpans)
                {
                    sb.Append(span.GetText());
                }
                var codeToAnnotate = sb.ToString();

                if (string.IsNullOrWhiteSpace(codeToAnnotate))
                {
                    MessageBox.Show("选中的内容为空", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                // 进度窗口
                var progressWindow = CreateProgressWindow();
                progressWindow.Show();

                var annotatedCode = await AIService.AnnotateCodeAsync(codeToAnnotate);

                progressWindow.Close();

                ShowResult(annotatedCode);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"错误: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private Window CreateProgressWindow()
        {
            return new Window
            {
                Title = "AI 注释",
                Width = 300,
                Height = 100,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                ResizeMode = ResizeMode.NoResize,
                Content = new StackPanel
                {
                    Margin = new Thickness(20),
                    Children =
                    {
                        new TextBlock { Text = "正在分析代码...", FontSize = 14 },
                        new ProgressBar { IsIndeterminate = true, Height = 15, Margin = new Thickness(0, 10, 0, 0) }
                    }
                }
            };
        }

        private void ShowResult(string annotatedCode)
        {
            var textBox = new TextBox
            {
                Text = annotatedCode,
                IsReadOnly = true,
                FontFamily = new FontFamily("Consolas, Microsoft YaHei UI"),
                FontSize = 13,
                Background = new SolidColorBrush(Color.FromRgb(30, 30, 30)),
                Foreground = new SolidColorBrush(Color.FromRgb(220, 220, 220)),
                BorderThickness = new Thickness(0),
                AcceptsReturn = true,
                TextWrapping = TextWrapping.NoWrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(15)
            };

            var window = new Window
            {
                Title = "AI 代码注释结果",
                Width = 800,
                Height = 500,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Background = new SolidColorBrush(Color.FromRgb(30, 30, 30)),
                Content = textBox
            };
            window.Show();
        }

        public override bool IsVisible(IMenuItemContext context)
        {
            return context.Find<IDocumentViewer>() != null;
        }
    }

    [ExportMenuItem(Header = "AI 注释选中代码", OwnerGuid = MenuConstants.APP_MENU_EDIT_GUID, Group = MenuConstants.GROUP_APP_MENU_EDIT_FIND, Order = 9000)]
    sealed class AnnotateCodeMenuCommand : MenuItemBase
    {
        [Import]
        IDocumentTabService DocumentTabService { get; set; } = null!;

        public override async void Execute(IMenuItemContext context)
        {
            try
            {
                var tab = DocumentTabService.ActiveTab;
                var documentViewer = tab?.TryGetDocumentViewer();
                if (documentViewer == null)
                {
                    MessageBox.Show("请先打开代码文件", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                var textView = documentViewer.TextView;

                if (textView.Selection.IsEmpty)
                {
                    MessageBox.Show("请先用鼠标选中要注释的代码", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                var sb = new System.Text.StringBuilder();
                foreach (var span in textView.Selection.SelectedSpans)
                {
                    sb.Append(span.GetText());
                }
                var codeToAnnotate = sb.ToString();

                if (string.IsNullOrWhiteSpace(codeToAnnotate))
                {
                    MessageBox.Show("选中的内容为空", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                var progressWindow = new Window
                {
                    Title = "AI 注释",
                    Width = 300,
                    Height = 100,
                    WindowStartupLocation = WindowStartupLocation.CenterScreen,
                    ResizeMode = ResizeMode.NoResize,
                    Content = new StackPanel
                    {
                        Margin = new Thickness(20),
                        Children =
                        {
                            new TextBlock { Text = "正在分析代码...", FontSize = 14 },
                            new ProgressBar { IsIndeterminate = true, Height = 15, Margin = new Thickness(0, 10, 0, 0) }
                        }
                    }
                };
                progressWindow.Show();

                var annotatedCode = await AIService.AnnotateCodeAsync(codeToAnnotate);
                progressWindow.Close();

                var textBox = new TextBox
                {
                    Text = annotatedCode,
                    IsReadOnly = true,
                    FontFamily = new FontFamily("Consolas, Microsoft YaHei UI"),
                    FontSize = 13,
                    Background = new SolidColorBrush(Color.FromRgb(30, 30, 30)),
                    Foreground = new SolidColorBrush(Color.FromRgb(220, 220, 220)),
                    BorderThickness = new Thickness(0),
                    AcceptsReturn = true,
                    TextWrapping = TextWrapping.NoWrap,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                    Padding = new Thickness(15)
                };

                var window = new Window
                {
                    Title = "AI 代码注释结果",
                    Width = 800,
                    Height = 500,
                    WindowStartupLocation = WindowStartupLocation.CenterScreen,
                    Background = new SolidColorBrush(Color.FromRgb(30, 30, 30)),
                    Content = textBox
                };
                window.Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"错误: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public override bool IsVisible(IMenuItemContext context)
        {
            return DocumentTabService.ActiveTab?.TryGetDocumentViewer() != null;
        }
    }
}
