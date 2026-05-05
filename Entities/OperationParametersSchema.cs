using System.ComponentModel.DataAnnotations;

namespace EsbOne.Entities;

public class OperationParameterSchema
{
    public int Id { get; set; }
    public string Type { get; set; }
    public string? Fomrmat { get; set; }
}