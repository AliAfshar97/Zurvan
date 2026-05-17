namespace Zorvan.Entities;

public class Operation
{
    public int Id { get; set; }
    public int ServiceId { get; set; }
    public Service Service { get; set; }
    public string Path { get; set; }        
    public string HttpMethod { get; set; }  
    public string? Body { get; set; }
    public ICollection<Header>? Headers { get; set; }
    public int Priority { get; set; } = 0;
    public int TimeOut { get; set; } = 0;    
    public string? Description { get; set; }
    public string? RequestBody { get; set; }
    public string? RequestType { get; set; }
    public string? ResponseBody { get; set; }
    public string? Summary { get; set; }
    public IList<OperationParameter> Parameters { get; set; }
}