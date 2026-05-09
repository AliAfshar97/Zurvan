namespace EsbOne.Swagger
{
    public class RequestBodyDefinition
    {
        public string ContentType { get; set; } = "application/json";
        public bool Required { get; set; }
        public string Description { get; set; }
        public SchemaNode Schema { get; set; }
    }

    public class SchemaNode
    {
        public string Type { get; set; }          // object, array, string...
        public string Format { get; set; }
        public Dictionary<string, SchemaNode> Properties { get; set; }
        public SchemaNode Items { get; set; }      // for arrays
    }
}
