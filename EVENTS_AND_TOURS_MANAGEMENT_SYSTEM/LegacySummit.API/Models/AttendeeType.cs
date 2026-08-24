using System.ComponentModel.DataAnnotations;

namespace LegacySummit.API.Models
{
    public class AttendeeType
    {
        [Key]
        public int TypeId { get; set; }
        public string? TypeName { get; set; }
        public decimal Fee { get; set; }
    }
}
