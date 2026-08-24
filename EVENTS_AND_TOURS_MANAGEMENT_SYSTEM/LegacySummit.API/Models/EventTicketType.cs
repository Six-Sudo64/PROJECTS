using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace LegacySummit.API.Models
{
    public class EventTicketType
    {
        [Key]
        public int EventTicketTypeId { get; set; }
        public int EventId { get; set; }
        [JsonIgnore]
        public Event Event { get; set; } = null!;

        [MaxLength(80)]
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Benefits { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int Capacity { get; set; }
        public bool IsActive { get; set; } = true;
        public int SortOrder { get; set; }
    }
}
