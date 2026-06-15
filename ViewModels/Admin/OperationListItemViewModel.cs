namespace Zurvan.ViewModels.Admin;

public class OperationListItemViewModel
{
    public int Id { get; set; }
    public int ServiceId { get; set; }
    public string ServiceDisplayName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public string ServiceVersion { get; set; } = string.Empty;
    public string HttpMethod { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public int Priority { get; set; }
    public int TimeOut { get; set; }
    public string GatewayUrl { get; set; } = string.Empty;
}

public class OperationTestViewModel
{
    public OperationFormViewModel Operation { get; set; } = new();
    public string ServiceName { get; set; } = string.Empty;
    public string ServiceVersion { get; set; } = string.Empty;
    public string ServiceDisplayName { get; set; } = string.Empty;
    public string TargetUrl { get; set; } = string.Empty;
    public string GatewayBaseUrl { get; set; } = string.Empty;
    public string GatewayCallUrl { get; set; } = string.Empty;
    public string TokenUrl { get; set; } = string.Empty;
}
