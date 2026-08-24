using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace LegacySummit.API.Models
{
    public class Evaluation
    {
        [Key]
        public int EvaluationId { get; set; }
        public int? EventId { get; set; }
        public Event? Event { get; set; }
        public int? AttendeeId { get; set; }
        public Attendee? Attendee { get; set; }

        // SECTION A: Attendee Profile
        public string? AgeGroup { get; set; }

        // SECTION B: Overall Event Experience
        public int OverallExperience { get; set; } // 1-5
        public int EventOrganisation { get; set; } // 1-5
        public int RegistrationProcess { get; set; } // 1-5
        public int VenueFacilities { get; set; } // 1-5
        public int ProgrammeContent { get; set; } // 1-5
        public int TimeManagement { get; set; } // 1-5
        public int NetworkingOpportunities { get; set; } // 1-5
        public int RelevanceOfTopics { get; set; } // 1-5
        public int ValueForMoney { get; set; } // 1-5

        // SECTION C: Speaker & Session Evaluation
        public string? SpeakerEvaluationsJson { get; set; } // JSON array of SpeakerEvaluation

        // SECTION D: Learning & Impact
        public int InspiredLeadership { get; set; } // 1-5
        public int GainedBusinessInsights { get; set; } // 1-5
        public int LearnedApplyStrategies { get; set; } // 1-5
        public int EncouragedInnovation { get; set; } // 1-5
        public int ExpandedNetwork { get; set; } // 1-5
        public int MotivatedLegacy { get; set; } // 1-5

        // SECTION E: Networking & Connections
        public bool MadeValuableConnections { get; set; }
        public int NetworkingRating { get; set; } // 1-5
        public string? NetworkingTypesWantedJson { get; set; } // JSON array of strings

        // SECTION F: Future Summit Preferences
        public string? FutureSpeakersJson { get; set; } // JSON array of strings
        public string? SpecificSpeakers { get; set; }
        public string? MotivationalTopic { get; set; }

        // SECTION G: Future Engagement
        public string? AttendAgain { get; set; } // DefinitelyNo, ProbablyNo, NotSure, ProbablyYes, DefinitelyYes
        public int RecommendScore { get; set; } // 0-10
        public string? FutureProgrammesJson { get; set; } // JSON array of strings
        public bool JoinCommunity { get; set; }
        public string? PreferredChannel { get; set; } // WhatsApp, Email, LinkedIn, SMS

        // SECTION H: Open Feedback
        public string? BestPart { get; set; }
        public string? ChangeSuggestion { get; set; }
        public string? AdditionalComments { get; set; }
        public bool AllowTestimonial { get; set; }

        // Optional Contact Info (if user fills it)
        public string? Name { get; set; }
        public string? Organisation { get; set; }
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }

        // System fields
        public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
    }

    // Helper class for SpeakerEvaluation (used only for JSON serialization)
    public class SpeakerEvaluation
    {
        public string SpeakerName { get; set; } = string.Empty;
        public int InspirationLevel { get; set; } // 1-5
        public int ContentRelevance { get; set; } // 1-5
        public string? BiggestTakeaway { get; set; }
    }
}
