namespace LegacySummit.API.Models
{
    public class EvaluationDto
    {
        public int EventId { get; set; }
        // SECTION A
        public string? AgeGroup { get; set; }

        // SECTION B
        public int OverallExperience { get; set; }
        public int EventOrganisation { get; set; }
        public int RegistrationProcess { get; set; }
        public int VenueFacilities { get; set; }
        public int ProgrammeContent { get; set; }
        public int TimeManagement { get; set; }
        public int NetworkingOpportunities { get; set; }
        public int RelevanceOfTopics { get; set; }
        public int ValueForMoney { get; set; }

        // SECTION C
        public List<SpeakerEvaluationDto>? SpeakerEvaluations { get; set; }

        // SECTION D
        public int InspiredLeadership { get; set; }
        public int GainedBusinessInsights { get; set; }
        public int LearnedApplyStrategies { get; set; }
        public int EncouragedInnovation { get; set; }
        public int ExpandedNetwork { get; set; }
        public int MotivatedLegacy { get; set; }

        // SECTION E
        public bool MadeValuableConnections { get; set; }
        public int NetworkingRating { get; set; }
        public List<string>? NetworkingTypesWanted { get; set; }

        // SECTION F
        public List<string>? FutureSpeakers { get; set; }
        public string? SpecificSpeakers { get; set; }
        public string? MotivationalTopic { get; set; }

        // SECTION G
        public string? AttendAgain { get; set; }
        public int RecommendScore { get; set; }
        public List<string>? FutureProgrammes { get; set; }
        public bool JoinCommunity { get; set; }
        public string? PreferredChannel { get; set; }

        // SECTION H
        public string? BestPart { get; set; }
        public string? ChangeSuggestion { get; set; }
        public string? AdditionalComments { get; set; }
        public bool AllowTestimonial { get; set; }

        // Optional Contact Info
        public string? Name { get; set; }
        public string? Organisation { get; set; }
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
    }

    public class SpeakerEvaluationDto
    {
        public string SpeakerName { get; set; } = string.Empty;
        public int InspirationLevel { get; set; }
        public int ContentRelevance { get; set; }
        public string? BiggestTakeaway { get; set; }
    }
}
