using System.ComponentModel.DataAnnotations;

namespace LegacySummit.API.Models
{
    public class ExternalScan
    {
        [Key]
        public int Id { get; set; }
        public int? EventId { get; set; }
        public Event? Event { get; set; }
        public string QrCodeValue { get; set; } = string.Empty;
        public string DeviceInfo { get; set; } = string.Empty;
        public DateTime ScannedAt { get; set; }
    }
}
