using keymaster.ViewModels.Services;

namespace keymaster.ViewModels.Monitoring;

/// <summary>Katalogændringer for servicens MCP-server, nyeste først.</summary>
public class McpChangesMonitoringViewModel
{
    public ServiceHeaderViewModel Header { get; set; } = new();
    public List<McpChangeRowViewModel> Changes { get; set; } = [];
}
