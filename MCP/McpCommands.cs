using System;
using System.ComponentModel.Composition;
using System.Windows;
using dnSpy.Contracts.Documents.Tabs;
using dnSpy.Contracts.Menus;

namespace AICodeAnnotator.MCP
{
    /// <summary>
    /// 启动 MCP 服务器菜单命令
    /// </summary>
    [ExportMenuItem(Header = "启动 MCP 服务器", OwnerGuid = MenuConstants.APP_MENU_EDIT_GUID, Group = MenuConstants.GROUP_APP_MENU_EDIT_FIND, Order = 9100)]
    sealed class StartMcpServerCommand : MenuItemBase
    {
        private static McpServer? _server;

        [Import]
        IDocumentTabService DocumentTabService { get; set; } = null!;

        public override void Execute(IMenuItemContext context)
        {
            try
            {
                if (_server == null)
                {
                    _server = new McpServer { DocumentTabService = DocumentTabService };
                    _server.OnLog += msg => System.Diagnostics.Debug.WriteLine(msg);
                }

                if (_server.IsRunning)
                {
                    MessageBox.Show($"MCP 服务器已在运行\nhttp://127.0.0.1:{_server.Port}/mcp", "MCP 服务器", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                _server.Start(McpServer.DefaultPort);
                
                if (_server.IsRunning)
                {
                    MessageBox.Show(
                        $"MCP 服务器已启动！\n\n" +
                        $"端点:\n" +
                        $"  MCP: http://127.0.0.1:{_server.Port}/mcp\n" +
                        $"  状态: http://127.0.0.1:{_server.Port}/status\n" +
                        $"  工具列表: http://127.0.0.1:{_server.Port}/tools\n\n" +
                        $"在 AI 客户端中使用 MCP 端点连接 dnSpy",
                        "MCP 服务器", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"启动失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public override bool IsVisible(IMenuItemContext context) => true;

        public static McpServer? GetServer() => _server;
    }

    /// <summary>
    /// 停止 MCP 服务器菜单命令
    /// </summary>
    [ExportMenuItem(Header = "停止 MCP 服务器", OwnerGuid = MenuConstants.APP_MENU_EDIT_GUID, Group = MenuConstants.GROUP_APP_MENU_EDIT_FIND, Order = 9101)]
    sealed class StopMcpServerCommand : MenuItemBase
    {
        public override void Execute(IMenuItemContext context)
        {
            var server = StartMcpServerCommand.GetServer();
            if (server == null || !server.IsRunning)
            {
                MessageBox.Show("MCP 服务器未运行", "MCP 服务器", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            server.Stop();
            MessageBox.Show("MCP 服务器已停止", "MCP 服务器", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        public override bool IsVisible(IMenuItemContext context) => true;
    }
}
