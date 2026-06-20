#nullable enable
using System.ComponentModel;
using com.IvanMurzak.McpPlugin;

namespace com.IvanMurzak.Unity.MCP.Editor.API
{
    [AiToolType]
    public sealed class Tool_PingCompatibility
    {
        [AiTool("ping", Title = "Ping / Compatibility", ReadOnlyHint = true, IdempotentHint = true)]
        [Description("Compatibility shim for clients that call ping through the regular tool endpoint.")]
        public string Ping
        (
            [Description("Optional message to echo back.")]
            string? message = null
        )
        {
            return message ?? "pong";
        }
    }
}
