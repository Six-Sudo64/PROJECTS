using System.ComponentModel.DataAnnotations;

namespace LegacySummit.API.Models
{
    public class SupportQuestionDto
    {
        [Required, MaxLength(2000)]
        public string Question { get; set; } = string.Empty;
    }

    public class SupportAnswerDto
    {
        public string Answer { get; set; } = string.Empty;
        public string Mode { get; set; } = "guided";
        public List<string> Sources { get; set; } = new();
        public string EscalationLabel { get; set; } = "Event enquiries";
        public string EscalationPhone { get; set; } = "+26663791289";
        public string EscalationEmail { get; set; } = "events@scenery.co.ls";
        public string SystemSupportPhone { get; set; } = "+26659462702";
        public string SystemSupportEmail { get; set; } = "it@scenery.co.ls";
        public string EventEnquiriesPhone { get; set; } = "+26663791289";
        public string EventEnquiriesEmail { get; set; } = "events@scenery.co.ls";
    }
}
