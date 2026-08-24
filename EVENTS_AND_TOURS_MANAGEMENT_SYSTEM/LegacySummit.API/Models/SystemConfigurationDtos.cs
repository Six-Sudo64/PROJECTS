using System.ComponentModel.DataAnnotations;

namespace LegacySummit.API.Models
{
    public class PublicSystemProfileDto
    {
        public string BusinessName { get; set; } = "Scenery Events and Tours";
        public string HospitalityBrand { get; set; } = "Scenery Guesthouse";
        public List<string> Countries { get; set; } = new();
        public List<string> Organizations { get; set; } = new();
        public List<string> Positions { get; set; } = new();
        [Required, Phone]
        public string SystemSupportPhone { get; set; } = "+26659462702";
        [Required, EmailAddress]
        public string SystemSupportEmail { get; set; } = "it@scenery.co.ls";
        [Required, Phone]
        public string EventEnquiriesPhone { get; set; } = "+26663791289";
        [Required, EmailAddress]
        public string EventEnquiriesEmail { get; set; } = "events@scenery.co.ls";
    }
}
