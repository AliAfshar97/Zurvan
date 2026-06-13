namespace Zurvan.Entities
{
    public class Header
    {
        public int Id { get; set; }
        public int? OperationId { get; set; }
        public Operation? Operation { get; set; }
        public string Name { get; set; }
        public string Value { get; set; }
        public string? Description { get; set; }
    }
}
