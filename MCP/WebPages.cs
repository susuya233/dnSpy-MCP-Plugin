using System.Text;

namespace AICodeAnnotator.MCP
{
    public static class WebPages
    {
        private static string GetStyles()
        {
            return @"
* { margin: 0; padding: 0; box-sizing: border-box; }
body { font-family: 'Segoe UI', system-ui, sans-serif; background: #1e1e1e; color: #d4d4d4; line-height: 1.6; }
.container { max-width: 1400px; margin: 0 auto; padding: 20px; }
h1 { color: #569cd6; margin-bottom: 20px; }
h2 { color: #4ec9b0; margin: 15px 0 10px; font-size: 1.1em; }
.nav { background: #252526; padding: 15px 20px; margin-bottom: 20px; display: flex; gap: 20px; }
.nav a { color: #9cdcfe; text-decoration: none; }
.nav a:hover { color: #4fc3f7; }
.nav a.active { color: #4fc3f7; border-bottom: 2px solid #4fc3f7; }
.card { background: #252526; border-radius: 8px; padding: 20px; margin-bottom: 15px; }
.card-title { color: #dcdcaa; font-size: 1.1em; margin-bottom: 10px; }
table { width: 100%; border-collapse: collapse; margin-top: 10px; font-size: 13px; }
th, td { text-align: left; padding: 10px 12px; border-bottom: 1px solid #3c3c3c; }
th { background: #2d2d2d; color: #4ec9b0; position: sticky; top: 0; }
tr:hover { background: #2a2d2e; }
.tag { display: inline-block; padding: 2px 8px; border-radius: 4px; font-size: 11px; font-weight: 500; }
.tag-critical { background: #b71c1c; color: white; }
.tag-high { background: #d32f2f; color: white; }
.tag-medium { background: #f57c00; color: white; }
.tag-low { background: #1976d2; color: white; }
.tag-info { background: #388e3c; color: white; }
.btn { background: #0e639c; color: white; border: none; padding: 10px 20px; border-radius: 4px; cursor: pointer; margin-right: 10px; font-size: 13px; }
.btn:hover { background: #1177bb; }
.btn:disabled { background: #3c3c3c; cursor: not-allowed; }
pre, code { font-family: Consolas, monospace; font-size: 12px; }
.loading { text-align: center; padding: 40px; color: #808080; }
#results { margin-top: 20px; }
.search-box { width: 300px; padding: 8px 12px; background: #3c3c3c; border: 1px solid #555; color: #d4d4d4; border-radius: 4px; margin-right: 10px; }
.summary-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(150px, 1fr)); gap: 10px; margin: 15px 0; }
.summary-item { background: #1e1e1e; padding: 15px; border-radius: 6px; text-align: center; }
.summary-item .count { font-size: 24px; font-weight: bold; color: #4fc3f7; }
.summary-item .label { font-size: 12px; color: #808080; margin-top: 5px; }
.filter-bar { display: flex; gap: 10px; margin-bottom: 15px; flex-wrap: wrap; }
.filter-btn { background: #3c3c3c; border: none; color: #d4d4d4; padding: 6px 12px; border-radius: 4px; cursor: pointer; font-size: 12px; }
.filter-btn:hover, .filter-btn.active { background: #0e639c; }
.truncate { max-width: 300px; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
";
        }

        private static string GetNav(string active)
        {
            var sb = new StringBuilder();
            sb.Append("<div class='nav'>");
            sb.Append("<a href='/' ").Append(active == "index" ? "class='active'" : "").Append(">首页</a>");
            sb.Append("<a href='/config.html' ").Append(active == "config" ? "class='active'" : "").Append(">配置</a>");
            sb.Append("<a href='/dangerous.html' ").Append(active == "dangerous" ? "class='active'" : "").Append(">漏洞扫描</a>");
            sb.Append("<a href='/types.html' ").Append(active == "types" ? "class='active'" : "").Append(">类型列表</a>");
            sb.Append("</div>");
            return sb.ToString();
        }

        public static string GetIndexPage(int port)
        {
            var sb = new StringBuilder();
            sb.Append("<!DOCTYPE html><html><head><meta charset='utf-8'><title>dnSpy MCP</title><style>").Append(GetStyles()).Append("</style></head><body>");
            sb.Append(GetNav("index"));
            sb.Append("<div class='container'><h1>dnSpy MCP Server</h1>");
            sb.Append("<div class='card'><div class='card-title'>服务器状态</div><p style='color:#4caf50'>● 运行中 - 端口 ").Append(port).Append("</p></div>");
            sb.Append("<div class='card'><div class='card-title'>API 端点</div><table>");
            sb.Append("<tr><th>端点</th><th>方法</th><th>说明</th></tr>");
            sb.Append("<tr><td>/mcp</td><td>POST</td><td>MCP JSON-RPC 接口</td></tr>");
            sb.Append("<tr><td>/api/metadata</td><td>GET</td><td>程序集元数据</td></tr>");
            sb.Append("<tr><td>/api/types</td><td>GET</td><td>类型列表</td></tr>");
            sb.Append("<tr><td>/api/dangerous</td><td>GET</td><td>漏洞扫描结果</td></tr>");
            sb.Append("<tr><td>/api/current</td><td>GET</td><td>当前视图代码</td></tr>");
            sb.Append("<tr><td>/tools</td><td>GET</td><td>完整工具列表 (JSON)</td></tr>");
            sb.Append("</table></div>");
            sb.Append("<div class='card'><div class='card-title'>支持的漏洞类型</div>");
            sb.Append("<div class='summary-grid'>");
            sb.Append("<div class='summary-item'><div class='count'>SQL</div><div class='label'>SQL注入</div></div>");
            sb.Append("<div class='summary-item'><div class='count'>RCE</div><div class='label'>命令执行</div></div>");
            sb.Append("<div class='summary-item'><div class='count'>Deser</div><div class='label'>反序列化</div></div>");
            sb.Append("<div class='summary-item'><div class='count'>Upload</div><div class='label'>文件上传</div></div>");
            sb.Append("<div class='summary-item'><div class='count'>XSS</div><div class='label'>跨站脚本</div></div>");
            sb.Append("<div class='summary-item'><div class='count'>SSRF</div><div class='label'>服务端请求伪造</div></div>");
            sb.Append("<div class='summary-item'><div class='count'>XXE</div><div class='label'>XML外部实体</div></div>");
            sb.Append("<div class='summary-item'><div class='count'>LDAP</div><div class='label'>LDAP注入</div></div>");
            sb.Append("</div></div></div></body></html>");
            return sb.ToString();
        }

        public static string GetConfigPage(int port)
        {
            var sb = new StringBuilder();
            sb.Append("<!DOCTYPE html><html><head><meta charset='utf-8'><title>配置 - dnSpy MCP</title><style>").Append(GetStyles()).Append("</style></head><body>");
            sb.Append(GetNav("config"));
            sb.Append("<div class='container'><h1>MCP 配置</h1>");
            sb.Append("<div class='card'><div class='card-title'>服务器信息</div>");
            sb.Append("<p><strong>端口:</strong> ").Append(port).Append("</p>");
            sb.Append("<p><strong>MCP 端点:</strong> http://127.0.0.1:").Append(port).Append("/mcp</p></div>");
            
            sb.Append("<div class='card'><div class='card-title'>漏洞检测规则</div><table>");
            sb.Append("<tr><th>类别</th><th>危险函数</th><th>风险等级</th></tr>");
            sb.Append("<tr><td>SQL注入</td><td>ExecuteNonQuery, ExecuteReader, SqlCommand, CommandText</td><td><span class='tag tag-high'>High</span></td></tr>");
            sb.Append("<tr><td>命令执行</td><td>Process.Start, ProcessStartInfo, cmd.exe, powershell</td><td><span class='tag tag-critical'>Critical</span></td></tr>");
            sb.Append("<tr><td>反序列化</td><td>BinaryFormatter, ObjectStateFormatter, XmlSerializer</td><td><span class='tag tag-critical'>Critical</span></td></tr>");
            sb.Append("<tr><td>文件上传</td><td>SaveAs, HttpPostedFile, IFormFile, FileName</td><td><span class='tag tag-high'>High</span></td></tr>");
            sb.Append("<tr><td>路径穿越</td><td>Path.Combine, ../, ..\\ </td><td><span class='tag tag-high'>High</span></td></tr>");
            sb.Append("<tr><td>XSS</td><td>Response.Write, innerHTML</td><td><span class='tag tag-high'>High</span></td></tr>");
            sb.Append("<tr><td>SSRF</td><td>WebClient, HttpWebRequest, WebRequest.Create</td><td><span class='tag tag-medium'>Medium</span></td></tr>");
            sb.Append("<tr><td>XXE</td><td>XmlDocument, XmlTextReader, LoadXml</td><td><span class='tag tag-high'>High</span></td></tr>");
            sb.Append("<tr><td>LDAP注入</td><td>DirectorySearcher, DirectoryEntry</td><td><span class='tag tag-high'>High</span></td></tr>");
            sb.Append("<tr><td>弱加密</td><td>MD5, SHA1, DES, RC2</td><td><span class='tag tag-medium'>Medium</span></td></tr>");
            sb.Append("<tr><td>反射</td><td>Assembly.Load, Activator.CreateInstance, MethodInfo.Invoke</td><td><span class='tag tag-high'>High</span></td></tr>");
            sb.Append("</table></div></div></body></html>");
            return sb.ToString();
        }

        public static string GetDangerousPage(int port)
        {
            var sb = new StringBuilder();
            sb.Append("<!DOCTYPE html><html><head><meta charset='utf-8'><title>漏洞扫描 - dnSpy MCP</title><style>").Append(GetStyles()).Append("</style></head><body>");
            sb.Append(GetNav("dangerous"));
            sb.Append("<div class='container'><h1>漏洞扫描</h1>");
            sb.Append("<div class='card'>");
            sb.Append("<button class='btn' id='scanBtn' onclick='scan()'>开始扫描</button>");
            sb.Append("<span id='status' style='margin-left:15px;color:#808080'></span>");
            sb.Append("</div>");
            sb.Append("<div id='summary'></div>");
            sb.Append("<div id='filters' style='display:none'></div>");
            sb.Append("<div id='results'></div></div>");
            
            // JavaScript
            sb.Append("<script>");
            sb.Append("let allFindings=[];let currentFilter='all';");
            sb.Append("async function scan(){");
            sb.Append("document.getElementById('scanBtn').disabled=true;");
            sb.Append("document.getElementById('status').textContent='扫描中...';");
            sb.Append("document.getElementById('summary').innerHTML='';");
            sb.Append("document.getElementById('filters').style.display='none';");
            sb.Append("document.getElementById('results').innerHTML='<div class=\"loading\">正在扫描所有加载的程序集...</div>';");
            sb.Append("try{");
            sb.Append("const res=await fetch('/api/dangerous');const data=await res.json();const r=data.result;");
            sb.Append("document.getElementById('scanBtn').disabled=false;");
            sb.Append("if(r.error){document.getElementById('results').innerHTML='<div class=\"card\" style=\"color:#f44336\">错误: '+r.error+'</div>';document.getElementById('status').textContent='';return;}");
            sb.Append("allFindings=r.findings||[];");
            sb.Append("document.getElementById('status').textContent='完成，发现 '+r.count+' 个问题';");
            sb.Append("renderSummary(r.summary||{});");
            sb.Append("renderFilters(r.categories||[]);");
            sb.Append("renderFindings(allFindings);");
            sb.Append("}catch(e){document.getElementById('scanBtn').disabled=false;document.getElementById('results').innerHTML='<div class=\"card\">'+e.message+'</div>';document.getElementById('status').textContent='';}}");
            
            sb.Append("function renderSummary(summary){");
            sb.Append("let h='<div class=\"card\"><div class=\"card-title\">扫描摘要</div><div class=\"summary-grid\">';");
            sb.Append("let total=0;for(let k in summary){total+=summary[k];h+='<div class=\"summary-item\"><div class=\"count\">'+summary[k]+'</div><div class=\"label\">'+k+'</div></div>';}");
            sb.Append("h='<div class=\"card\"><div class=\"card-title\">扫描摘要 - 共 '+total+' 个问题</div><div class=\"summary-grid\">'+h.substring(h.indexOf('<div class=\"summary-grid\">')+25);");
            sb.Append("h+='</div></div>';document.getElementById('summary').innerHTML=h;}");
            
            sb.Append("function renderFilters(cats){");
            sb.Append("if(cats.length===0)return;");
            sb.Append("let h='<div class=\"card\"><div class=\"filter-bar\">';");
            sb.Append("h+='<button class=\"filter-btn active\" onclick=\"filterBy(\\'all\\')\">全部</button>';");
            sb.Append("cats.forEach(c=>{h+='<button class=\"filter-btn\" onclick=\"filterBy(\\''+c+'\\')\">'+c+'</button>';});");
            sb.Append("h+='</div></div>';document.getElementById('filters').innerHTML=h;document.getElementById('filters').style.display='block';}");
            
            sb.Append("function filterBy(cat){currentFilter=cat;");
            sb.Append("document.querySelectorAll('.filter-btn').forEach(b=>b.classList.remove('active'));");
            sb.Append("event.target.classList.add('active');");
            sb.Append("let filtered=cat==='all'?allFindings:allFindings.filter(f=>f.category===cat);");
            sb.Append("renderFindings(filtered);}");
            
            sb.Append("function renderFindings(findings){");
            sb.Append("if(findings.length===0){document.getElementById('results').innerHTML='<div class=\"card\" style=\"color:#4caf50\">未发现问题</div>';return;}");
            sb.Append("let h='<div class=\"card\"><table><tr><th>程序集</th><th>位置 (Caller)</th><th>危险函数 (Sink)</th><th>类别</th><th>风险</th><th>说明</th><th>操作</th></tr>';");
            sb.Append("findings.slice(0,500).forEach(f=>{");
            sb.Append("let sc=f.severity==='critical'?'tag-critical':f.severity==='high'?'tag-high':f.severity==='medium'?'tag-medium':'tag-low';");
            sb.Append("h+='<tr><td class=\"truncate\" title=\"'+f.assembly+'\">'+f.assembly+'</td>';");
            sb.Append("h+='<td class=\"truncate\" title=\"'+f.methodFullName+'\"><code>'+f.methodFullName+'</code></td>';");
            sb.Append("h+='<td class=\"truncate\" title=\"'+f.fullSink+'\"><code>'+f.fullSink+'</code></td>';");
            sb.Append("h+='<td>'+f.category+'</td>';");
            sb.Append("h+='<td><span class=\"tag '+sc+'\">'+f.severity+'</span></td>';");
            sb.Append("h+='<td>'+f.description+'</td>';");
            sb.Append("h+='<td><button class=\"btn\" style=\"padding:4px 8px;font-size:11px\" onclick=\"trace(\\''+f.methodFullName+'\\')\">溯源</button></td></tr>';});");
            sb.Append("h+='</table>';");
            sb.Append("if(findings.length>500)h+='<p style=\"color:#808080;margin-top:10px\">显示前500条，共'+findings.length+'条</p>';");
            sb.Append("h+='</div>';document.getElementById('results').innerHTML=h;}");
            sb.Append("async function trace(method) {");
            sb.Append("  document.getElementById('status').textContent = '正在溯源 ' + method + '...';");
            sb.Append("  try {");
            sb.Append("    const res = await fetch('/mcp', { method: 'POST', body: JSON.stringify({ jsonrpc: '2.0', method: 'trace_call_chain', params: { targetMethod: method }, id: Date.now() }) });");
            sb.Append("    const data = await res.json(); const r = data.result;");
            sb.Append("    let html = '<div style=\"background:#1a1a2e;color:#eee;padding:20px;border-radius:8px;max-width:800px;max-height:500px;overflow:auto;font-family:monospace;font-size:13px\">';");
            sb.Append("    html += '<h3 style=\"color:#4caf50;margin:0 0 15px 0\">🔍 调用链追溯结果</h3>';");
            sb.Append("    html += '<div style=\"margin-bottom:10px;padding:8px;background:#252545;border-radius:4px\"><b>目标:</b> ' + (r.ShortName || r.Method) + '</div>';");
            sb.Append("    let hasEntry = false;");
            sb.Append("    function buildHtml(node, depth) {");
            sb.Append("      let indent = '&nbsp;'.repeat(depth * 4);");
            sb.Append("      let name = node.ShortName || node.Method || '?';");
            sb.Append("      let style = node.IsEntryPoint ? 'color:#ff5722;font-weight:bold' : 'color:#90caf9';");
            sb.Append("      let mark = node.IsEntryPoint ? '<span style=\"color:#ffc107\">⚠️ ' + node.EntryPointType + '</span> ' : '';");
            sb.Append("      if (node.IsEntryPoint) hasEntry = true;");
            sb.Append("      html += '<div style=\"margin:3px 0\">' + indent + (depth > 0 ? '↳ ' : '') + mark + '<span style=\"' + style + '\">' + name + '</span></div>';");
            sb.Append("      (node.Callers || []).forEach(c => buildHtml(c, depth + 1));");
            sb.Append("    }");
            sb.Append("    buildHtml(r, 0);");
            sb.Append("    if (hasEntry) html += '<div style=\"margin-top:15px;padding:10px;background:#4a1a1a;border-left:3px solid #ff5722;border-radius:4px\"><b>⚠️ 风险:</b> 发现用户可控入口点，参数可能可控！</div>';");
            sb.Append("    else html += '<div style=\"margin-top:15px;padding:10px;background:#1a4a1a;border-left:3px solid #4caf50;border-radius:4px\"><b>✅ 结论:</b> 未发现明显用户入口点</div>';");
            sb.Append("    html += '</div>';");
            sb.Append("    let modal = document.createElement('div');");
            sb.Append("    modal.style = 'position:fixed;top:0;left:0;right:0;bottom:0;background:rgba(0,0,0,0.8);display:flex;align-items:center;justify-content:center;z-index:9999';");
            sb.Append("    modal.innerHTML = html;");
            sb.Append("    modal.onclick = () => modal.remove();");
            sb.Append("    document.body.appendChild(modal);");
            sb.Append("    document.getElementById('status').textContent = '溯源完成';");
            sb.Append("  } catch (e) { alert('溯源失败: ' + e.message); document.getElementById('status').textContent = ''; }");
            sb.Append("}");
            sb.Append("</script></body></html>");
            return sb.ToString();
        }

        public static string GetTypesPage(int port)
        {
            var sb = new StringBuilder();
            sb.Append("<!DOCTYPE html><html><head><meta charset='utf-8'><title>类型列表 - dnSpy MCP</title><style>").Append(GetStyles()).Append("</style></head><body>");
            sb.Append(GetNav("types"));
            sb.Append("<div class='container'><h1>类型列表</h1>");
            sb.Append("<div class='card'>");
            sb.Append("<input type='text' class='search-box' id='q' placeholder='搜索类型名称...' oninput='filter()'>");
            sb.Append("<button class='btn' onclick='load()'>加载类型</button>");
            sb.Append("<span id='status' style='margin-left:15px;color:#808080'></span>");
            sb.Append("</div>");
            sb.Append("<div id='results'></div></div>");
            sb.Append("<script>");
            sb.Append("let all=[];");
            sb.Append("async function load(){document.getElementById('status').textContent='加载中...';document.getElementById('results').innerHTML='';");
            sb.Append("try{const res=await fetch('/api/types');const data=await res.json();");
            sb.Append("if(data.result.error){document.getElementById('results').innerHTML='<div class=\"card\">'+data.result.error+'</div>';document.getElementById('status').textContent='';return;}");
            sb.Append("all=data.result.types||[];document.getElementById('status').textContent='共 '+all.length+' 个类型';render(all);}");
            sb.Append("catch(e){document.getElementById('results').innerHTML='<div class=\"card\">'+e.message+'</div>';document.getElementById('status').textContent='';}}");
            sb.Append("function filter(){const q=document.getElementById('q').value.toLowerCase();render(all.filter(t=>(t.name||'').toLowerCase().includes(q)||(t.fullName||'').toLowerCase().includes(q)));}");
            sb.Append("function render(types){let h='<div class=\"card\"><table><tr><th>名称</th><th>命名空间</th><th>类型</th><th>方法数</th></tr>';");
            sb.Append("types.slice(0,200).forEach(t=>{");
            sb.Append("let tag=t.isInterface?'<span class=\"tag tag-info\">Interface</span>':t.isEnum?'<span class=\"tag tag-medium\">Enum</span>':'<span class=\"tag tag-low\">Class</span>';");
            sb.Append("h+='<tr><td>'+(t.name||'?')+'</td><td>'+(t.ns||'-')+'</td><td>'+tag+'</td><td>'+(t.methodCount||0)+'</td></tr>';});");
            sb.Append("h+='</table>';if(types.length>200)h+='<p style=\"color:#808080;margin-top:10px\">显示前200个，共 '+types.length+' 个</p>';");
            sb.Append("h+='</div>';document.getElementById('results').innerHTML=h;}");
            sb.Append("</script></body></html>");
            return sb.ToString();
        }
    }
}
