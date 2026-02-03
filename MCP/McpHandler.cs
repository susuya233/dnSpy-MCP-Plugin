using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Windows;
using dnSpy.Contracts.Documents;
using dnSpy.Contracts.Documents.Tabs;
using dnSpy.Contracts.Documents.Tabs.DocViewer;
using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace AICodeAnnotator.MCP
{
    public class McpHandler
    {
        private readonly IDocumentTabService _tabService;

        // 漏洞规则定义
        private static readonly Dictionary<string, VulnCategory> VulnRules = new()
        {
            // SQL 注入
            ["ExecuteNonQuery"] = new("SQL注入", "high", "直接执行SQL语句"),
            ["ExecuteReader"] = new("SQL注入", "high", "执行SQL查询"),
            ["ExecuteScalar"] = new("SQL注入", "high", "执行SQL返回单值"),
            ["SqlCommand"] = new("SQL注入", "medium", "SQL命令对象"),
            ["OracleCommand"] = new("SQL注入", "medium", "Oracle命令"),
            ["MySqlCommand"] = new("SQL注入", "medium", "MySQL命令"),
            ["CommandText"] = new("SQL注入", "medium", "SQL命令文本"),
            
            // 命令执行
            ["Process.Start"] = new("命令执行", "critical", "启动外部进程"),
            ["ProcessStartInfo"] = new("命令执行", "critical", "进程启动信息"),
            ["cmd.exe"] = new("命令执行", "critical", "命令行调用"),
            ["powershell"] = new("命令执行", "critical", "PowerShell调用"),
            ["/bin/sh"] = new("命令执行", "critical", "Shell调用"),
            
            // 反序列化
            ["BinaryFormatter"] = new("反序列化", "critical", "二进制反序列化"),
            ["ObjectStateFormatter"] = new("反序列化", "critical", "对象状态格式化器"),
            ["NetDataContractSerializer"] = new("反序列化", "critical", ".NET数据契约序列化"),
            ["SoapFormatter"] = new("反序列化", "critical", "SOAP格式化器"),
            ["LosFormatter"] = new("反序列化", "critical", "LOS格式化器"),
            ["XmlSerializer"] = new("反序列化", "medium", "XML序列化"),
            ["JavaScriptSerializer"] = new("反序列化", "high", "JS序列化器"),
            ["Deserialize"] = new("反序列化", "medium", "反序列化方法"),
            
            // 文件操作
            ["File.ReadAllText"] = new("文件操作", "medium", "读取文件"),
            ["File.WriteAllText"] = new("文件操作", "medium", "写入文件"),
            ["File.Delete"] = new("文件操作", "high", "删除文件"),
            ["Directory.Delete"] = new("文件操作", "high", "删除目录"),
            ["Path.Combine"] = new("路径穿越", "medium", "路径拼接"),
            ["../"] = new("路径穿越", "high", "路径穿越特征"),
            
            // 文件上传
            ["SaveAs"] = new("文件上传", "high", "保存上传文件"),
            ["HttpPostedFile"] = new("文件上传", "medium", "HTTP上传文件"),
            ["IFormFile"] = new("文件上传", "medium", "表单文件"),
            
            // XSS
            ["Response.Write"] = new("XSS", "high", "直接输出响应"),
            ["innerHTML"] = new("XSS", "high", "HTML内容设置"),
            
            // SSRF
            ["WebClient"] = new("SSRF", "medium", "Web客户端"),
            ["HttpWebRequest"] = new("SSRF", "medium", "HTTP请求"),
            ["WebRequest.Create"] = new("SSRF", "high", "创建Web请求"),
            ["DownloadString"] = new("SSRF", "high", "下载字符串"),
            
            // 弱加密
            ["MD5"] = new("弱加密", "medium", "MD5哈希"),
            ["SHA1"] = new("弱加密", "medium", "SHA1哈希"),
            ["DES"] = new("弱加密", "high", "DES加密"),
            
            // 反射
            ["Assembly.Load"] = new("反射", "high", "动态加载程序集"),
            ["Activator.CreateInstance"] = new("反射", "high", "动态创建实例"),
            ["MethodInfo.Invoke"] = new("反射", "high", "反射调用"),
            
            // LDAP/XXE
            ["DirectorySearcher"] = new("LDAP注入", "high", "LDAP搜索"),
            ["XmlTextReader"] = new("XXE", "high", "XML读取器"),
            ["LoadXml"] = new("XXE", "high", "加载XML"),
        };

        public McpHandler(IDocumentTabService tabService)
        {
            _tabService = tabService;
        }

        public object GetToolsList()
        {
            return new
            {
                tools = new object[]
                {
                    // 基础信息
                    new { name = "get_metadata", description = "获取所有加载程序集的元数据信息" },
                    new { name = "list_assemblies", description = "列出所有加载的程序集" },
                    new { name = "list_types", description = "列出程序集中的所有类型" },
                    new { name = "list_methods", description = "列出指定类型的所有方法", inputSchema = new { type = "object", properties = new { typeName = new { type = "string" } } } },
                    new { name = "list_fields", description = "列出指定类型的所有字段", inputSchema = new { type = "object", properties = new { typeName = new { type = "string" } } } },
                    
                    // 代码获取
                    new { name = "get_current_code", description = "获取当前视图中的反编译代码" },
                    new { name = "get_selected_code", description = "获取当前选中的代码" },
                    new { name = "decompile_type", description = "反编译指定类型", inputSchema = new { type = "object", properties = new { typeName = new { type = "string" } } } },
                    new { name = "decompile_method", description = "反编译指定方法", inputSchema = new { type = "object", properties = new { typeName = new { type = "string" }, methodName = new { type = "string" } } } },
                    
                    // 搜索功能
                    new { name = "search_types", description = "搜索类型名称", inputSchema = new { type = "object", properties = new { query = new { type = "string" } } } },
                    new { name = "search_methods", description = "搜索方法名称", inputSchema = new { type = "object", properties = new { query = new { type = "string" } } } },
                    new { name = "search_strings", description = "搜索字符串常量", inputSchema = new { type = "object", properties = new { query = new { type = "string" } } } },
                    new { name = "search_code", description = "在代码中搜索文本", inputSchema = new { type = "object", properties = new { query = new { type = "string" } } } },
                    
                    // 交叉引用
                    new { name = "xrefs_to", description = "查找对指定方法的调用(谁调用了它)", inputSchema = new { type = "object", properties = new { typeName = new { type = "string" }, methodName = new { type = "string" } } } },
                    new { name = "xrefs_from", description = "查找方法调用的其他方法(它调用了谁)", inputSchema = new { type = "object", properties = new { typeName = new { type = "string" }, methodName = new { type = "string" } } } },
                    
                    // 安全分析
                    new { name = "scan_vulnerabilities", description = "扫描所有程序集的安全漏洞" },
                    new { name = "find_dangerous_calls", description = "查找危险函数调用" },
                    new { name = "find_entry_points", description = "查找入口点(HTTP处理器、API端点等)" },
                    new { name = "find_crypto_usage", description = "查找加密函数使用" },
                    new { name = "find_sql_queries", description = "查找SQL查询" },
                    new { name = "find_file_operations", description = "查找文件操作" },
                    new { name = "find_network_calls", description = "查找网络调用" },
                    new { name = "find_reflection_usage", description = "查找反射使用" },
                    new { name = "find_serialization", description = "查找序列化/反序列化" },
                    
                    // 统计分析
                    new { name = "get_statistics", description = "获取程序集统计信息" },
                    new { name = "list_imports", description = "列出导入的程序集" },
                    new { name = "list_exports", description = "列出导出的类型" },
                    
                    // 新增的高级分析工具
                    new { name = "get_type_hierarchy", description = "查看类继承树", inputSchema = new { type = "object", properties = new { typeName = new { type = "string" } } } },
                    new { name = "get_constants", description = "提取类型中使用的所有常量", inputSchema = new { type = "object", properties = new { typeName = new { type = "string" } } } },
                    new { name = "list_resources", description = "列出程序集中的所有资源文件" },
                    new { name = "get_resource_content", description = "获取资源文件内容摘要", inputSchema = new { type = "object", properties = new { resourceName = new { type = "string" } } } },
                    new { name = "find_hardcoded_secrets", description = "扫描代码中可能的硬编码密钥(API Key, Tokens等)" },
                    new { name = "get_method_body", description = "获取方法的原始 IL 指令", inputSchema = new { type = "object", properties = new { typeName = new { type = "string" }, methodName = new { type = "string" } } } },
                    new { name = "find_implementations", description = "查找实现了指定接口的所有类", inputSchema = new { type = "object", properties = new { interfaceName = new { type = "string" } } } },
                    new { name = "list_strings", description = "列出程序集中定义的所有字符串常量" },
                    new { name = "get_file_info", description = "获取程序集文件的详细信息(哈希、签名等)" },
                    
                    // 漏洞溯源与参数审计
                    new { name = "trace_call_chain", description = "追溯方法的完整调用链(Source to Sink)", inputSchema = new { type = "object", properties = new { targetMethod = new { type = "string" }, maxDepth = new { type = "integer" } } } },
                    new { name = "analyze_taint", description = "分析方法参数的来源及可控性", inputSchema = new { type = "object", properties = new { typeName = new { type = "string" }, methodName = new { type = "string" } } } },
                }
            };
        }

        public string HandleRequest(JsonRpcRequest request)
        {
            object? result = null;
            object? error = null;

            try
            {
                result = request.method switch
                {
                    "tools/list" => GetToolsList(),
                    "tools/call" => HandleToolCall(request.@params),
                    "get_metadata" or "list_assemblies" => GetMetadata(),
                    "list_types" => ListTypes(),
                    "list_methods" => ListMethods(request.@params),
                    "list_fields" => ListFields(request.@params),
                    "get_current_code" => GetCurrentCodeSafe(),
                    "get_selected_code" => GetSelectedCodeSafe(),
                    "search_types" => SearchTypes(request.@params),
                    "search_methods" => SearchMethods(request.@params),
                    "search_strings" => SearchStrings(request.@params),
                    "xrefs_to" => FindXrefsTo(request.@params),
                    "xrefs_from" => FindXrefsFrom(request.@params),
                    "scan_vulnerabilities" or "find_dangerous_calls" => ScanVulnerabilities(),
                    "find_entry_points" => FindEntryPoints(),
                    "find_crypto_usage" => FindByCategory("弱加密"),
                    "find_sql_queries" => FindByCategory("SQL注入"),
                    "find_file_operations" => FindByCategory("文件操作"),
                    "find_network_calls" => FindByCategory("SSRF"),
                    "find_reflection_usage" => FindByCategory("反射"),
                    "find_serialization" => FindByCategory("反序列化"),
                    "get_statistics" => GetStatistics(),
                    "list_imports" => ListImports(),
                    "list_exports" => ListExports(),
                    "get_type_hierarchy" => GetTypeHierarchy(request.@params),
                    "get_constants" => GetConstants(request.@params),
                    "list_resources" => ListResources(),
                    "get_resource_content" => GetResourceContent(request.@params),
                    "find_hardcoded_secrets" => FindHardcodedSecrets(),
                    "get_method_body" => GetMethodBody(request.@params),
                    "find_implementations" => FindImplementations(request.@params),
                    "list_strings" => ListStrings(),
                    "get_file_info" => GetFileInfo(),
                    "trace_call_chain" => TraceCallChain(request.@params),
                    "analyze_taint" => AnalyzeTaint(request.@params),
                    "decompile_type" => DecompileType(request.@params),
                    "decompile_method" => DecompileMethod(request.@params),
                    "search_code" => SearchCode(request.@params),
                    _ => null
                };

                if (result == null)
                    error = new { code = -32601, message = $"Unknown method: {request.method}" };
            }
            catch (Exception ex)
            {
                error = new { code = -32000, message = ex.Message };
            }

            return JsonSerializer.Serialize(new { jsonrpc = "2.0", result, error, id = request.id });
        }

        private object HandleToolCall(JsonElement? @params)
        {
            if (@params == null) return new { error = "No params" };
            var toolName = @params.Value.TryGetProperty("name", out var n) ? n.GetString() : null;
            var args = @params.Value.TryGetProperty("arguments", out var a) ? a : (JsonElement?)null;
            
            return toolName switch
            {
                "get_metadata" or "list_assemblies" => GetMetadata(),
                "list_types" => ListTypes(),
                "list_methods" => ListMethods(args),
                "search_types" => SearchTypes(args),
                "search_methods" => SearchMethods(args),
                "search_strings" => SearchStrings(args),
                "xrefs_to" => FindXrefsTo(args),
                "xrefs_from" => FindXrefsFrom(args),
                "scan_vulnerabilities" or "find_dangerous_calls" => ScanVulnerabilities(),
                "find_entry_points" => FindEntryPoints(),
                "get_statistics" => GetStatistics(),
                "get_type_hierarchy" => GetTypeHierarchy(args),
                "get_constants" => GetConstants(args),
                "list_resources" => ListResources(),
                "get_resource_content" => GetResourceContent(args),
                "find_hardcoded_secrets" => FindHardcodedSecrets(),
                "get_method_body" => GetMethodBody(args),
                "find_implementations" => FindImplementations(args),
                "list_strings" => ListStrings(),
                "get_file_info" => GetFileInfo(),
                "trace_call_chain" => TraceCallChain(args),
                "analyze_taint" => AnalyzeTaint(args),
                "decompile_type" => DecompileType(args),
                "decompile_method" => DecompileMethod(args),
                "search_code" => SearchCode(args),
                _ => new { error = $"Unknown tool: {toolName}" }
            };
        }

        private List<IDsDocument> GetDocuments()
        {
            return Application.Current.Dispatcher.Invoke(() =>
                _tabService.DocumentTreeView.DocumentService.GetDocuments().ToList());
        }

        private object GetMetadata()
        {
            var result = new List<object>();
            try
            {
                foreach (var doc in GetDocuments())
                {
                    var module = doc.ModuleDef;
                    if (module != null)
                    {
                        result.Add(new
                        {
                            name = module.Name?.String ?? "Unknown",
                            assembly = module.Assembly?.Name?.String ?? "Unknown",
                            version = module.Assembly?.Version?.ToString() ?? "0.0.0.0",
                            runtime = module.RuntimeVersion,
                            typeCount = module.Types.Count,
                            filepath = doc.Filename
                        });
                    }
                }
            }
            catch (Exception ex) { return new { error = ex.Message }; }
            return new { assemblies = result, count = result.Count };
        }

        private object ListTypes()
        {
            var types = new List<object>();
            try
            {
                foreach (var doc in GetDocuments())
                {
                    var module = doc.ModuleDef;
                    if (module == null) continue;
                    foreach (var type in module.Types)
                    {
                        types.Add(new
                        {
                            name = type.Name?.String ?? "",
                            fullName = type.FullName ?? "",
                            ns = type.Namespace?.String ?? "",
                            isClass = type.IsClass,
                            isInterface = type.IsInterface,
                            isEnum = type.IsEnum,
                            isAbstract = type.IsAbstract,
                            isSealed = type.IsSealed,
                            methodCount = type.Methods.Count,
                            fieldCount = type.Fields.Count,
                            baseType = type.BaseType?.FullName
                        });
                    }
                }
            }
            catch (Exception ex) { return new { error = ex.Message }; }
            return new { types, count = types.Count };
        }

        private object ListMethods(JsonElement? @params)
        {
            var typeName = GetParam(@params, "typeName") ?? "";
            var methods = new List<object>();
            try
            {
                foreach (var doc in GetDocuments())
                {
                    var module = doc.ModuleDef;
                    if (module == null) continue;
                    foreach (var type in module.Types)
                    {
                        if (!string.IsNullOrEmpty(typeName) && !type.FullName.Contains(typeName, StringComparison.OrdinalIgnoreCase))
                            continue;
                        foreach (var method in type.Methods)
                        {
                            methods.Add(new
                            {
                                name = method.Name?.String ?? "",
                                fullName = method.FullName,
                                returnType = method.ReturnType?.FullName ?? "void",
                                parameters = method.Parameters.Select(p => new { name = p.Name, type = p.Type?.FullName }).ToList(),
                                isPublic = method.IsPublic,
                                isStatic = method.IsStatic,
                                isVirtual = method.IsVirtual,
                                declaringType = type.FullName
                            });
                        }
                    }
                }
            }
            catch (Exception ex) { return new { error = ex.Message }; }
            return new { methods, count = methods.Count };
        }

        private object ListFields(JsonElement? @params)
        {
            var typeName = GetParam(@params, "typeName") ?? "";
            var fields = new List<object>();
            try
            {
                foreach (var doc in GetDocuments())
                {
                    var module = doc.ModuleDef;
                    if (module == null) continue;
                    foreach (var type in module.Types)
                    {
                        if (!string.IsNullOrEmpty(typeName) && !type.FullName.Contains(typeName, StringComparison.OrdinalIgnoreCase))
                            continue;
                        foreach (var field in type.Fields)
                        {
                            fields.Add(new
                            {
                                name = field.Name?.String ?? "",
                                type = field.FieldType?.FullName ?? "",
                                isPublic = field.IsPublic,
                                isStatic = field.IsStatic,
                                declaringType = type.FullName
                            });
                        }
                    }
                }
            }
            catch (Exception ex) { return new { error = ex.Message }; }
            return new { fields, count = fields.Count };
        }

        private object GetCurrentCodeSafe()
        {
            try
            {
                return Application.Current.Dispatcher.Invoke(new Func<object>(() =>
                {
                    var viewer = _tabService.ActiveTab?.TryGetDocumentViewer();
                    if (viewer == null) return new { error = "No active viewer" };
                    var text = viewer.TextView.TextBuffer.CurrentSnapshot.GetText();
                    return new { code = text, length = text.Length };
                }));
            }
            catch (Exception ex) { return new { error = ex.Message }; }
        }

        private object GetSelectedCodeSafe()
        {
            try
            {
                return Application.Current.Dispatcher.Invoke(new Func<object>(() =>
                {
                    var viewer = _tabService.ActiveTab?.TryGetDocumentViewer();
                    if (viewer == null) return new { error = "No active viewer" };
                    var sel = viewer.TextView.Selection;
                    if (sel.IsEmpty) return new { error = "No selection", code = "" };
                    var text = string.Join("", sel.SelectedSpans.Select(s => s.GetText()));
                    return new { code = text, length = text.Length };
                }));
            }
            catch (Exception ex) { return new { error = ex.Message }; }
        }

        private object SearchTypes(JsonElement? @params)
        {
            var query = GetParam(@params, "query") ?? "";
            if (string.IsNullOrEmpty(query)) return new { error = "query required" };
            
            var results = new List<object>();
            try
            {
                foreach (var doc in GetDocuments())
                {
                    var module = doc.ModuleDef;
                    if (module == null) continue;
                    foreach (var type in module.Types)
                    {
                        if (type.FullName.Contains(query, StringComparison.OrdinalIgnoreCase))
                        {
                            results.Add(new { fullName = type.FullName, ns = type.Namespace?.String ?? "", methodCount = type.Methods.Count });
                        }
                    }
                }
            }
            catch (Exception ex) { return new { error = ex.Message }; }
            return new { results, count = results.Count };
        }

        private object SearchMethods(JsonElement? @params)
        {
            var query = GetParam(@params, "query") ?? "";
            if (string.IsNullOrEmpty(query)) return new { error = "query required" };
            
            var results = new List<object>();
            try
            {
                foreach (var doc in GetDocuments())
                {
                    var module = doc.ModuleDef;
                    if (module == null) continue;
                    foreach (var type in module.Types)
                    {
                        foreach (var method in type.Methods)
                        {
                            if ((method.Name?.String ?? "").Contains(query, StringComparison.OrdinalIgnoreCase))
                            {
                                results.Add(new { name = method.Name?.String, declaringType = type.FullName, returnType = method.ReturnType?.FullName });
                            }
                        }
                    }
                }
            }
            catch (Exception ex) { return new { error = ex.Message }; }
            return new { results, count = results.Count };
        }

        private object SearchStrings(JsonElement? @params)
        {
            var query = GetParam(@params, "query") ?? "";
            if (string.IsNullOrEmpty(query)) return new { error = "query required" };
            
            var results = new List<object>();
            try
            {
                foreach (var doc in GetDocuments())
                {
                    var module = doc.ModuleDef;
                    if (module == null) continue;
                    foreach (var type in module.Types)
                    {
                        foreach (var method in type.Methods)
                        {
                            if (method.Body == null) continue;
                            foreach (var instr in method.Body.Instructions)
                            {
                                if (instr.OpCode.Code == Code.Ldstr && instr.Operand is string str)
                                {
                                    if (str.Contains(query, StringComparison.OrdinalIgnoreCase))
                                    {
                                        results.Add(new { value = str.Length > 100 ? str.Substring(0, 100) + "..." : str, method = method.Name?.String, type = type.FullName, offset = instr.Offset });
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex) { return new { error = ex.Message }; }
            return new { results, count = results.Count };
        }

        private object FindXrefsTo(JsonElement? @params)
        {
            var targetMethod = GetParam(@params, "methodName") ?? "";
            var typeName = GetParam(@params, "typeName") ?? "";
            if (string.IsNullOrEmpty(targetMethod)) return new { error = "methodName required" };
            
            var refs = new List<object>();
            try
            {
                foreach (var doc in GetDocuments())
                {
                    var module = doc.ModuleDef;
                    if (module == null) continue;
                    foreach (var type in module.Types)
                    {
                        foreach (var method in type.Methods)
                        {
                            if (method.Body == null) continue;
                            foreach (var instr in method.Body.Instructions)
                            {
                                if (instr.Operand is IMethod calledMethod)
                                {
                                    bool match = false;
                                    if (!string.IsNullOrEmpty(typeName))
                                    {
                                        match = (calledMethod.DeclaringType?.FullName?.Equals(typeName, StringComparison.OrdinalIgnoreCase) == true) &&
                                                (calledMethod.Name?.ToString()?.Equals(targetMethod, StringComparison.OrdinalIgnoreCase) == true);
                                    }
                                    else
                                    {
                                        match = (calledMethod.Name?.ToString()?.Equals(targetMethod, StringComparison.OrdinalIgnoreCase) == true);
                                    }

                                    if (match)
                                    {
                                        refs.Add(new { caller = method.FullName, callee = calledMethod.FullName, offset = instr.Offset });
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex) { return new { error = ex.Message }; }
            return new { references = refs, count = refs.Count };
        }

        private object FindXrefsFrom(JsonElement? @params)
        {
            var sourceMethod = GetParam(@params, "methodName") ?? "";
            var typeName = GetParam(@params, "typeName") ?? "";
            if (string.IsNullOrEmpty(sourceMethod)) return new { error = "methodName required" };
            
            var calls = new List<object>();
            try
            {
                foreach (var doc in GetDocuments())
                {
                    var module = doc.ModuleDef;
                    if (module == null) continue;
                    foreach (var type in module.Types)
                    {
                        if (!string.IsNullOrEmpty(typeName) && !type.FullName.Equals(typeName, StringComparison.OrdinalIgnoreCase))
                            continue;

                        foreach (var method in type.Methods)
                        {
                            if (!method.Name.String.Equals(sourceMethod, StringComparison.OrdinalIgnoreCase)) continue;
                            if (method.Body == null) continue;
                            foreach (var instr in method.Body.Instructions)
                            {
                                if (instr.Operand is IMethod calledMethod)
                                {
                                    calls.Add(new { callee = calledMethod.FullName, offset = instr.Offset });
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex) { return new { error = ex.Message }; }
            return new { calls, count = calls.Count };
        }

        private object FindEntryPoints()
        {
            var entryPatterns = new[] { "Controller", "Handler", "Endpoint", "Api", "Service", "Page", "Main", "OnGet", "OnPost", "Execute", "Invoke" };
            var results = new List<object>();
            try
            {
                foreach (var doc in GetDocuments())
                {
                    var module = doc.ModuleDef;
                    if (module == null) continue;
                    foreach (var type in module.Types)
                    {
                        var typeName = type.Name?.String ?? "";
                        var isController = entryPatterns.Any(p => typeName.Contains(p, StringComparison.OrdinalIgnoreCase));
                        if (isController)
                        {
                            foreach (var method in type.Methods.Where(m => m.IsPublic && !m.IsConstructor))
                            {
                                results.Add(new { type = type.FullName, method = method.Name?.String, returnType = method.ReturnType?.FullName, paramCount = method.Parameters.Count });
                            }
                        }
                    }
                }
            }
            catch (Exception ex) { return new { error = ex.Message }; }
            return new { entryPoints = results, count = results.Count };
        }

        private object FindByCategory(string category)
        {
            var findings = new List<object>();
            try
            {
                foreach (var doc in GetDocuments())
                {
                    var module = doc.ModuleDef;
                    if (module == null) continue;
                    foreach (var type in module.Types)
                    {
                        foreach (var method in type.Methods)
                        {
                            if (method.Body == null) continue;
                            foreach (var instr in method.Body.Instructions)
                            {
                                var operand = instr.Operand?.ToString() ?? "";
                                foreach (var rule in VulnRules.Where(r => r.Value.Category == category))
                                {
                                    if (operand.Contains(rule.Key, StringComparison.OrdinalIgnoreCase))
                                    {
                                        findings.Add(new { type = type.FullName, method = method.Name?.String, sink = rule.Key, severity = rule.Value.Severity, description = rule.Value.Description });
                                        break;
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex) { return new { error = ex.Message }; }
            return new { findings, count = findings.Count, category };
        }

        private object ScanVulnerabilities()
        {
            var findings = new List<object>();
            var summary = new Dictionary<string, int>();
            try
            {
                foreach (var doc in GetDocuments())
                {
                    var module = doc.ModuleDef;
                    if (module == null) continue;
                    var assemblyName = module.Assembly?.Name?.String ?? module.Name?.String ?? "Unknown";
                    foreach (var type in module.Types)
                    {
                        ScanType(type, assemblyName, findings, summary);
                        foreach (var nested in type.NestedTypes)
                            ScanType(nested, assemblyName, findings, summary);
                    }
                }
            }
            catch (Exception ex) { return new { error = ex.Message }; }
            return new { findings, count = findings.Count, summary, categories = summary.Keys.ToList() };
        }

        private void ScanType(TypeDef type, string assemblyName, List<object> findings, Dictionary<string, int> summary)
        {
            // 跳过系统/框架命名空间
            var ns = type.Namespace?.ToString() ?? "";
            if (ns.StartsWith("System", StringComparison.OrdinalIgnoreCase) ||
                ns.StartsWith("Microsoft", StringComparison.OrdinalIgnoreCase) ||
                ns.StartsWith("Windows", StringComparison.OrdinalIgnoreCase) ||
                assemblyName.StartsWith("System", StringComparison.OrdinalIgnoreCase) ||
                assemblyName.StartsWith("mscorlib", StringComparison.OrdinalIgnoreCase) ||
                assemblyName.StartsWith("netstandard", StringComparison.OrdinalIgnoreCase))
                return;

            foreach (var method in type.Methods)
            {
                if (method.Body == null) continue;
                foreach (var instr in method.Body.Instructions)
                {
                    var operand = instr.Operand?.ToString() ?? "";
                    foreach (var rule in VulnRules)
                    {
                        if (operand.Contains(rule.Key, StringComparison.OrdinalIgnoreCase))
                        {
                            findings.Add(new { 
                                assembly = assemblyName, 
                                type = type.FullName, 
                                method = method.Name, 
                                methodFullName = method.FullName, // 完整的调用者方法名
                                category = rule.Value.Category, 
                                severity = rule.Value.Severity, 
                                sink = rule.Key, 
                                fullSink = operand, // 完整的危险函数签名
                                description = rule.Value.Description, 
                                offset = instr.Offset 
                            });
                            summary[rule.Value.Category] = summary.GetValueOrDefault(rule.Value.Category) + 1;
                            break;
                        }
                    }
                }
            }
        }

        private object GetStatistics()
        {
            int assemblies = 0, types = 0, methods = 0, fields = 0;
            try
            {
                foreach (var doc in GetDocuments())
                {
                    var module = doc.ModuleDef;
                    if (module == null) continue;
                    assemblies++;
                    types += module.Types.Count;
                    foreach (var type in module.Types)
                    {
                        methods += type.Methods.Count;
                        fields += type.Fields.Count;
                    }
                }
            }
            catch (Exception ex) { return new { error = ex.Message }; }
            return new { assemblies, types, methods, fields };
        }

        private object ListImports()
        {
            var imports = new List<object>();
            try
            {
                foreach (var doc in GetDocuments())
                {
                    var module = doc.ModuleDef;
                    if (module == null) continue;
                    foreach (var asmRef in module.GetAssemblyRefs())
                    {
                        imports.Add(new { name = asmRef.Name?.String, version = asmRef.Version?.ToString() });
                    }
                }
            }
            catch (Exception ex) { return new { error = ex.Message }; }
            return new { imports = imports.Distinct().ToList(), count = imports.Count };
        }

        private object ListExports()
        {
            var exports = new List<object>();
            try
            {
                foreach (var doc in GetDocuments())
                {
                    var module = doc.ModuleDef;
                    if (module == null) continue;
                    foreach (var type in module.Types.Where(t => t.IsPublic))
                    {
                        exports.Add(new { fullName = type.FullName, methodCount = type.Methods.Count(m => m.IsPublic) });
                    }
                }
            }
            catch (Exception ex) { return new { error = ex.Message }; }
            return new { exports, count = exports.Count };
        }

        private object GetTypeHierarchy(JsonElement? @params)
        {
            var typeName = GetParam(@params, "typeName") ?? "";
            if (string.IsNullOrEmpty(typeName)) return new { error = "typeName required" };

            try
            {
                var bases = new List<string>();
                var derived = new List<string>();
                TypeDef? targetType = null;

                foreach (var doc in GetDocuments())
                {
                    var module = doc.ModuleDef;
                    if (module == null) continue;
                    foreach (var type in module.Types)
                    {
                        if (type.FullName.Equals(typeName, StringComparison.OrdinalIgnoreCase))
                            targetType = type;
                        
                        // 查找派生类
                        if (type.BaseType != null && type.BaseType.FullName.Equals(typeName, StringComparison.OrdinalIgnoreCase))
                            derived.Add(type.FullName);
                    }
                }

                if (targetType != null)
                {
                    var current = targetType.BaseType;
                    while (current != null)
                    {
                        bases.Add(current.FullName);
                        current = current.ResolveTypeDef()?.BaseType;
                    }
                }

                return new { type = typeName, baseTypes = bases, derivedTypes = derived };
            }
            catch (Exception ex) { return new { error = ex.Message }; }
        }

        private object GetConstants(JsonElement? @params)
        {
            var typeName = GetParam(@params, "typeName") ?? "";
            if (string.IsNullOrEmpty(typeName)) return new { error = "typeName required" };

            var constants = new HashSet<string>();
            try
            {
                foreach (var doc in GetDocuments())
                {
                    var module = doc.ModuleDef;
                    if (module == null) continue;
                    foreach (var type in module.Types)
                    {
                        if (!type.FullName.Contains(typeName, StringComparison.OrdinalIgnoreCase)) continue;
                        foreach (var method in type.Methods)
                        {
                            if (method.Body == null) continue;
                            foreach (var instr in method.Body.Instructions)
                            {
                                if (instr.OpCode.Code == Code.Ldstr && instr.Operand is string s)
                                    constants.Add(s);
                                else if (instr.IsLdcI4())
                                    constants.Add(instr.GetLdcI4Value().ToString());
                            }
                        }
                    }
                }
            }
            catch (Exception ex) { return new { error = ex.Message }; }
            return new { type = typeName, constants = constants.OrderBy(c => c).ToList(), count = constants.Count };
        }

        private object ListResources()
        {
            var resources = new List<object>();
            try
            {
                foreach (var doc in GetDocuments())
                {
                    var module = doc.ModuleDef;
                    if (module == null) continue;
                    foreach (var res in module.Resources)
                    {
                        resources.Add(new { name = res.Name.ToString(), type = res.ResourceType.ToString() });
                    }
                }
            }
            catch (Exception ex) { return new { error = ex.Message }; }
            return new { resources, count = resources.Count };
        }

        private object GetResourceContent(JsonElement? @params)
        {
            var resName = GetParam(@params, "resourceName") ?? "";
            if (string.IsNullOrEmpty(resName)) return new { error = "resourceName required" };

            try
            {
                foreach (var doc in GetDocuments())
                {
                    var module = doc.ModuleDef;
                    if (module == null) continue;
                    var res = module.Resources.FirstOrDefault(r => (r.Name ?? "").ToString().Contains(resName, StringComparison.OrdinalIgnoreCase));
                    if (res is EmbeddedResource er)
                    {
                        var data = er.CreateReader().ToArray();
                        var bytes = data.Take(Math.Min(data.Length, 1024)).ToArray();
                        return new { name = res.Name.ToString(), length = data.Length, hexPreview = BitConverter.ToString(bytes).Replace("-", " "), isTruncated = data.Length > 1024 };
                    }
                }
            }
            catch (Exception ex) { return new { error = ex.Message }; }
            return new { error = "Resource not found" };
        }

        private object SearchCode(JsonElement? @params)
        {
            var query = GetParam(@params, "query") ?? "";
            if (string.IsNullOrEmpty(query)) return new { error = "query required" };

            var results = new List<object>();
            try
            {
                foreach (var doc in GetDocuments())
                {
                    var module = doc.ModuleDef;
                    if (module == null) continue;
                    foreach (var type in module.Types)
                    {
                        foreach (var method in type.Methods)
                        {
                            if (method.Body == null) continue;
                            bool found = false;
                            foreach (var instr in method.Body.Instructions)
                            {
                                if (instr.Operand?.ToString()?.Contains(query, StringComparison.OrdinalIgnoreCase) == true)
                                {
                                    found = true;
                                    break;
                                }
                            }

                            if (found || (method.Name ?? "").ToString().Contains(query, StringComparison.OrdinalIgnoreCase))
                            {
                                results.Add(new { method = method.FullName, type = type.FullName });
                            }
                            if (results.Count > 100) break;
                        }
                        if (results.Count > 100) break;
                    }
                }
            }
            catch (Exception ex) { return new { error = ex.Message }; }
            return new { results, count = results.Count, note = results.Count > 100 ? "结果已截断至前100条" : "" };
        }

        private object FindHardcodedSecrets()
        {
            var results = new List<object>();
            var patterns = new[] { "key", "secret", "token", "password", "aws", "slack", "github", "api" };
            try
            {
                foreach (var doc in GetDocuments())
                {
                    var module = doc.ModuleDef;
                    if (module == null) continue;
                    foreach (var type in module.Types)
                    {
                        foreach (var method in type.Methods)
                        {
                            if (method.Body == null) continue;
                            foreach (var instr in method.Body.Instructions)
                            {
                                if (instr.OpCode.Code == Code.Ldstr && instr.Operand is string s)
                                {
                                    if (patterns.Any(p => s.Contains(p, StringComparison.OrdinalIgnoreCase)) && s.Length > 8)
                                    {
                                        // 简单检查是否看起来像随机字符串(高熵)
                                        double entropy = CalculateEntropy(s);
                                        if (entropy > 3.5 || s.Any(char.IsDigit) && s.Any(char.IsLetter))
                                        {
                                            results.Add(new { value = s, method = method.FullName, entropy });
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex) { return new { error = ex.Message }; }
            return new { secrets = results, count = results.Count };
        }

        private double CalculateEntropy(string s)
        {
            var map = new Dictionary<char, int>();
            foreach (char c in s) map[c] = map.GetValueOrDefault(c) + 1;
            double result = 0;
            foreach (var count in map.Values)
            {
                double p = (double)count / s.Length;
                result -= p * Math.Log2(p);
            }
            return result;
        }

        private object GetMethodBody(JsonElement? @params)
        {
            var typeName = GetParam(@params, "typeName") ?? "";
            var methodName = GetParam(@params, "methodName") ?? "";
            if (string.IsNullOrEmpty(typeName) || string.IsNullOrEmpty(methodName)) return new { error = "typeName and methodName required" };

            try
            {
                foreach (var doc in GetDocuments())
                {
                    var module = doc.ModuleDef;
                    if (module == null) continue;
                    var type = module.Find(typeName, true);
                    if (type == null) continue;
                    var method = type.Methods.FirstOrDefault(m => m.Name.String.Contains(methodName, StringComparison.OrdinalIgnoreCase));
                    if (method != null && method.Body != null)
                    {
                        var instrs = method.Body.Instructions.Select(i => new { offset = i.Offset, opCode = i.OpCode.Name, operand = i.Operand?.ToString() }).ToList();
                        return new { method = method.FullName, instructions = instrs, count = instrs.Count };
                    }
                }
            }
            catch (Exception ex) { return new { error = ex.Message }; }
            return new { error = "Method not found or has no body" };
        }

        private object DecompileType(JsonElement? @params)
        {
            // 在实际插件环境中，我们可以利用 IDocumentTabService 获取当前选中的语言并进行反编译
            // 这里提供一个基于当前视图的 fallback
            var typeName = GetParam(@params, "typeName") ?? "";
            try
            {
                return Application.Current.Dispatcher.Invoke(new Func<object>(() =>
                {
                    var activeTab = _tabService.ActiveTab;
                    if (activeTab != null)
                    {
                        // 如果当前就在看这个类，直接返回代码
                        var codeResult = GetCurrentCodeSafe() as dynamic;
                        var errorProp = codeResult?.GetType().GetProperty("error");
                        if (codeResult != null && errorProp?.GetValue(codeResult) == null)
                        {
                            return codeResult;
                        }
                    }
                    return new { note = "请在 dnSpy UI 中切换到目标类，然后使用 get_current_code。此处暂不支持离线全量反编译脚本化调用。", type = typeName };
                }));
            }
            catch (Exception ex) { return new { error = ex.Message }; }
        }

        private object DecompileMethod(JsonElement? @params)
        {
            return DecompileType(@params); // Fallback to same logic
        }

        private object FindImplementations(JsonElement? @params)
        {
            var interfaceName = GetParam(@params, "interfaceName") ?? "";
            if (string.IsNullOrEmpty(interfaceName)) return new { error = "interfaceName required" };

            var results = new List<string>();
            try
            {
                foreach (var doc in GetDocuments())
                {
                    var module = doc.ModuleDef;
                    if (module == null) continue;
                    foreach (var type in module.Types)
                    {
                        if (type.HasInterfaces && type.Interfaces.Any(i => i.Interface.FullName.Contains(interfaceName, StringComparison.OrdinalIgnoreCase)))
                        {
                            results.Add(type.FullName);
                        }
                    }
                }
            }
            catch (Exception ex) { return new { error = ex.Message }; }
            return new { interfaceName, implementations = results, count = results.Count };
        }

        private object ListStrings()
        {
            var strings = new HashSet<string>();
            try
            {
                foreach (var doc in GetDocuments())
                {
                    var module = doc.ModuleDef;
                    if (module == null) continue;
                    foreach (var type in module.Types)
                    {
                        foreach (var method in type.Methods)
                        {
                            if (method.Body == null) continue;
                            foreach (var instr in method.Body.Instructions)
                            {
                                if (instr.OpCode.Code == Code.Ldstr && instr.Operand is string s && s.Length > 3)
                                    strings.Add(s);
                            }
                        }
                    }
                }
            }
            catch (Exception ex) { return new { error = ex.Message }; }
            // 限制返回数量
            var resultList = strings.OrderBy(s => s).Take(1000).ToList();
            return new { strings = resultList, count = resultList.Count, totalCount = strings.Count, note = strings.Count > 1000 ? "结果已截断至前1000条" : "" };
        }

        private object GetFileInfo()
        {
            var results = new List<object>();
            try
            {
                foreach (var doc in GetDocuments())
                {
                    var path = doc.Filename;
                    if (string.IsNullOrEmpty(path) || !System.IO.File.Exists(path)) continue;
                    
                    var info = new System.IO.FileInfo(path);
                    results.Add(new
                    {
                        name = info.Name,
                        path = info.FullName,
                        size = info.Length,
                        created = info.CreationTime,
                        modified = info.LastWriteTime,
                        md5 = GetMD5(path)
                    });
                }
            }
            catch (Exception ex) { return new { error = ex.Message }; }
            return new { files = results, count = results.Count };
        }

        private string GetMD5(string path)
        {
            using var md5 = System.Security.Cryptography.MD5.Create();
            using var stream = System.IO.File.OpenRead(path);
            var hash = md5.ComputeHash(stream);
            return BitConverter.ToString(hash).Replace("-", "").ToLower();
        }

        private object TraceCallChain(JsonElement? @params)
        {
            var target = GetParam(@params, "targetMethod") ?? "";
            var maxDepth = @params?.TryGetProperty("maxDepth", out var d) == true ? d.GetInt32() : 5;
            if (string.IsNullOrEmpty(target)) return new { error = "targetMethod required" };

            var visited = new HashSet<string>();
            var root = new CallNode { Method = target };
            BuildCallTree(root, 0, maxDepth, visited);

            return root;
        }

        private void BuildCallTree(CallNode node, int depth, int maxDepth, HashSet<string> visited)
        {
            if (depth >= maxDepth) return;
            if (visited.Contains(node.Method)) return;
            visited.Add(node.Method);

            var callers = FindXrefsTo(JsonSerializer.Deserialize<JsonElement>(JsonSerializer.Serialize(new { methodName = node.Method }))) as dynamic;
            if (callers != null && callers.references != null)
            {
                foreach (var refItem in callers.references)
                {
                    var callerName = (string)refItem.caller;
                    var shortName = GetShortMethodName(callerName);
                    var (isEntry, entryType) = CheckEntryPoint(callerName);
                    var child = new CallNode { 
                        Method = callerName, 
                        ShortName = shortName,
                        IsEntryPoint = isEntry,
                        EntryPointType = entryType
                    };
                    node.Callers.Add(child);
                    BuildCallTree(child, depth + 1, maxDepth, visited);
                }
            }
        }

        private class CallNode
        {
            public string Method { get; set; } = "";
            public string ShortName { get; set; } = "";
            public bool IsEntryPoint { get; set; } = false;
            public string EntryPointType { get; set; } = "";
            public List<CallNode> Callers { get; set; } = new();
        }

        // 入口点关键词 - 表示用户可控的输入源
        private static readonly string[] EntryPointPatterns = new[] {
            "Controller", "Handler", "Page_", "Main(", "ProcessRequest", 
            "OnGet", "OnPost", "Execute", "Invoke", "Service", "Api",
            "HttpRequest", "HttpResponse", "Session"
        };

        private string GetShortMethodName(string fullName)
        {
            // 简化方法名: "System.Void Namespace.Class::Method(params)" -> "Class.Method"
            try
            {
                var withoutReturn = fullName;
                var spaceIdx = fullName.IndexOf(' ');
                if (spaceIdx > 0) withoutReturn = fullName.Substring(spaceIdx + 1);
                
                var parenIdx = withoutReturn.IndexOf('(');
                if (parenIdx > 0) withoutReturn = withoutReturn.Substring(0, parenIdx);
                
                var parts = withoutReturn.Split(new[] { "::", "." }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2)
                    return parts[parts.Length - 2] + "." + parts[parts.Length - 1];
                return withoutReturn;
            }
            catch { return fullName; }
        }

        private (bool isEntry, string entryType) CheckEntryPoint(string methodName)
        {
            foreach (var pattern in EntryPointPatterns)
            {
                if (methodName.Contains(pattern, StringComparison.OrdinalIgnoreCase))
                {
                    var type = pattern switch {
                        "Controller" => "🎯 Web控制器",
                        "Handler" => "🔄 处理器",
                        "Page_" => "📄 ASP.NET页面",
                        "Main(" => "🚀 程序入口",
                        "ProcessRequest" => "✅ HTTP处理",
                        "OnGet" or "OnPost" => "🎯 Razor页面",
                        "HttpRequest" or "HttpResponse" => "⚠️ HTTP上下文",
                        "Session" => "⚠️ 会话数据",
                        _ => "❓ 可能入口"
                    };
                    return (true, type);
                }
            }
            return (false, "");
        }

        private object AnalyzeTaint(JsonElement? @params)
        {
            var typeName = GetParam(@params, "typeName") ?? "";
            var methodName = GetParam(@params, "methodName") ?? "";
            if (string.IsNullOrEmpty(typeName) || string.IsNullOrEmpty(methodName)) return new { error = "typeName and methodName required" };

            try
            {
                foreach (var doc in GetDocuments())
                {
                    var module = doc.ModuleDef;
                    if (module == null) continue;
                    var type = module.Find(typeName, true);
                    if (type == null) continue;
                    var method = type.Methods.FirstOrDefault(m => m.FullName.Contains(methodName, StringComparison.OrdinalIgnoreCase));
                    if (method == null || method.Body == null) continue;

                    var analysis = new List<object>();
                    var parameters = method.Parameters.Select(p => p.Name.ToString()).ToList();
                    
                    foreach (var instr in method.Body.Instructions)
                    {
                        // 检查参数加载指令
                        if (instr.IsLdarg())
                        {
                            int argIdx = GetArgIndex(instr);
                            var argName = method.Parameters[argIdx].Name.ToString();
                            analysis.Add(new { offset = instr.Offset, action = "加载参数", parameter = argName, controllable = true });
                        }
                        // 检查硬编码常量
                        else if (instr.OpCode.Code == Code.Ldstr || instr.IsLdcI4())
                        {
                            analysis.Add(new { offset = instr.Offset, action = "加载常量", value = instr.Operand?.ToString(), controllable = false });
                        }
                        // 检查是否调用了 Sink
                        foreach (var rule in VulnRules)
                        {
                            if (instr.Operand?.ToString()?.Contains(rule.Key, StringComparison.OrdinalIgnoreCase) == true)
                            {
                                analysis.Add(new { offset = instr.Offset, action = "调用危险函数", sink = rule.Key, note = "请人工核对参数流向" });
                            }
                        }
                    }

                    return new { method = method.FullName, parameters, analysis };
                }
            }
            catch (Exception ex) { return new { error = ex.Message }; }
            return new { error = "Method not found" };
        }

        private int GetArgIndex(Instruction instr)
        {
            if (instr.OpCode.Code == Code.Ldarg_0) return 0;
            if (instr.OpCode.Code == Code.Ldarg_1) return 1;
            if (instr.OpCode.Code == Code.Ldarg_2) return 2;
            if (instr.OpCode.Code == Code.Ldarg_3) return 3;
            if (instr.OpCode.Code == Code.Ldarg || instr.OpCode.Code == Code.Ldarg_S)
            {
                if (instr.Operand is Parameter p) return p.Index;
                if (instr.Operand is int i) return i;
            }
            return -1;
        }

        private string? GetParam(JsonElement? @params, string name)
        {
            if (@params == null) return null;
            return @params.Value.TryGetProperty(name, out var v) ? v.GetString() : null;
        }

        private record VulnCategory(string Category, string Severity, string Description);
    }
}
