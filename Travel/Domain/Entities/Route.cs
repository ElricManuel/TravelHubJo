namespace Domain.Entities
{
    public class Route : AuditEntity
    {
        public int Id { get; set; }
        public double Price { get; set; }
        public string Name { get; set; }

        // --- CHANGED: Store Image as Bytes ---
        public byte[]? PrivewImage { get; set; }
        public string? ImageContentType { get; set; }
        // -------------------------------------
    }
}