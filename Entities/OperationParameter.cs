namespace Zorvan.Entities;

public class OperationParameter
{
    public int Id { get; set; }
    public string Name { get; set; }
    //public string Type { get; set; }
    public string In { get; set; }
    public bool Required { get; set; }
    public string? Description { get; set; }
    //public OperationParameterSchema Schema { get; set; }
    public string? Type { get; set; }
    public string? Format { get; set; }
    public string? DefaultValue { get; set; }
}