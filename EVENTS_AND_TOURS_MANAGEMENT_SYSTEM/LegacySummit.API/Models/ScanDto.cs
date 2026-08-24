using System.ComponentModel.DataAnnotations;

namespace LegacySummit.API.Models
{
    public class ScanDto
    {
        [Required]
        public string TicketId { get; set; } = string.Empty;
        public string? QrData { get; set; }
        public string DeviceInfo { get; set; } = string.Empty;
        public int? ExternalTicketTypeId { get; set; }
    }
}
