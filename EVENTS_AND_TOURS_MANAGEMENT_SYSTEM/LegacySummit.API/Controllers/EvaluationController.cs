using LegacySummit.API.Data;
using LegacySummit.API.Models;
using LegacySummit.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace LegacySummit.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EvaluationController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IAuditService _audit;

        public EvaluationController(AppDbContext context, IAuditService audit)
        {
            _context = context;
            _audit = audit;
        }

        [HttpGet("mine")]
        [Authorize(Roles = SystemRoles.Client)]
        public async Task<IActionResult> Mine()
        {
            var attendeeId = await _context.Attendees
                .Where(a => a.UserId == User.GetUserId())
                .Select(a => (int?)a.AttendeeId)
                .FirstOrDefaultAsync();
            if (!attendeeId.HasValue) return NotFound(new { message = "Attendee profile not found." });
            var now = DateTime.UtcNow;
            var items = await _context.EventAttendances.AsNoTracking()
                .Where(a => a.AttendeeId == attendeeId && a.Status == EventAttendanceStatuses.Attended &&
                    a.Event.EvaluationEnabled)
                .OrderByDescending(a => a.Event.StartDate)
                .Select(a => new
                {
                    a.EventId, a.Event.EventName, a.Event.StartDate, a.Event.EndDate,
                    a.Event.Venue, a.TicketTypeNameSnapshot,
                    evaluationOpenAt = a.Event.EvaluationOpenAt,
                    evaluationCloseAt = a.Event.EvaluationCloseAt,
                    submitted = _context.Evaluations.Any(e => e.EventId == a.EventId && e.AttendeeId == attendeeId),
                    isOpen = (!a.Event.EvaluationOpenAt.HasValue || a.Event.EvaluationOpenAt <= now) &&
                        (!a.Event.EvaluationCloseAt.HasValue || a.Event.EvaluationCloseAt >= now)
                })
                .ToListAsync();
            return Ok(items);
        }

        [HttpPost("submit")]
        [Authorize(Roles = SystemRoles.Client)]
        public async Task<IActionResult> SubmitEvaluation([FromBody] EvaluationDto dto)
        {
            if (dto.EventId <= 0) return BadRequest(new { message = "Select the event being evaluated." });
            var attendee = await _context.Attendees.FirstOrDefaultAsync(a => a.UserId == User.GetUserId());
            if (attendee == null) return NotFound(new { message = "Attendee profile not found." });
            var attendance = await _context.EventAttendances
                .Include(a => a.Event)
                .FirstOrDefaultAsync(a => a.EventId == dto.EventId && a.AttendeeId == attendee.AttendeeId);
            if (attendance == null || attendance.Status != EventAttendanceStatuses.Attended)
                return Forbid();
            var now = DateTime.UtcNow;
            if (!attendance.Event.EvaluationEnabled ||
                (attendance.Event.EvaluationOpenAt.HasValue && now < attendance.Event.EvaluationOpenAt) ||
                (attendance.Event.EvaluationCloseAt.HasValue && now > attendance.Event.EvaluationCloseAt))
                return BadRequest(new { message = "The evaluation form is not open for this event." });
            if (await _context.Evaluations.AnyAsync(e => e.EventId == dto.EventId && e.AttendeeId == attendee.AttendeeId))
                return Conflict(new { message = "You have already submitted this event evaluation." });
            if (!ValidRatings(dto))
                return BadRequest(new { message = "Ratings must use the displayed scales." });

            var evaluation = new Evaluation
            {
                EventId = dto.EventId,
                AttendeeId = attendee.AttendeeId,
                AgeGroup = attendee.AgeGroup ?? dto.AgeGroup,
                OverallExperience = dto.OverallExperience,
                EventOrganisation = dto.EventOrganisation,
                RegistrationProcess = dto.RegistrationProcess,
                VenueFacilities = dto.VenueFacilities,
                ProgrammeContent = dto.ProgrammeContent,
                TimeManagement = dto.TimeManagement,
                NetworkingOpportunities = dto.NetworkingOpportunities,
                RelevanceOfTopics = dto.RelevanceOfTopics,
                ValueForMoney = dto.ValueForMoney,
                SpeakerEvaluationsJson = dto.SpeakerEvaluations != null ? JsonSerializer.Serialize(dto.SpeakerEvaluations) : null,
                InspiredLeadership = dto.InspiredLeadership,
                GainedBusinessInsights = dto.GainedBusinessInsights,
                LearnedApplyStrategies = dto.LearnedApplyStrategies,
                EncouragedInnovation = dto.EncouragedInnovation,
                ExpandedNetwork = dto.ExpandedNetwork,
                MotivatedLegacy = dto.MotivatedLegacy,
                MadeValuableConnections = dto.MadeValuableConnections,
                NetworkingRating = dto.NetworkingRating,
                NetworkingTypesWantedJson = dto.NetworkingTypesWanted != null ? JsonSerializer.Serialize(dto.NetworkingTypesWanted) : null,
                FutureSpeakersJson = dto.FutureSpeakers != null ? JsonSerializer.Serialize(dto.FutureSpeakers) : null,
                SpecificSpeakers = dto.SpecificSpeakers,
                MotivationalTopic = dto.MotivationalTopic,
                AttendAgain = dto.AttendAgain,
                RecommendScore = dto.RecommendScore,
                FutureProgrammesJson = dto.FutureProgrammes != null ? JsonSerializer.Serialize(dto.FutureProgrammes) : null,
                JoinCommunity = dto.JoinCommunity,
                PreferredChannel = dto.PreferredChannel,
                BestPart = dto.BestPart,
                ChangeSuggestion = dto.ChangeSuggestion,
                AdditionalComments = dto.AdditionalComments,
                AllowTestimonial = dto.AllowTestimonial,
                Name = $"{attendee.FirstName} {attendee.LastName}".Trim(),
                Organisation = attendee.Organization,
                Email = attendee.Email,
                PhoneNumber = attendee.Phone,
                SubmittedAt = now
            };
            _context.Evaluations.Add(evaluation);
            await _context.SaveChangesAsync();
            await _audit.WriteAsync(User, HttpContext, "evaluation.submit", "Evaluation",
                evaluation.EvaluationId.ToString(), $"Submitted evaluation for {attendance.Event.EventName}.");
            return Ok(new { message = "Thank you. Your evaluation was submitted securely.", evaluationId = evaluation.EvaluationId });
        }

        [HttpGet]
        [Authorize(Roles = SystemRoles.SystemAdmin + "," + SystemRoles.EventsTeam + "," +
            SystemRoles.InternalAuditor + "," + SystemRoles.GeneralManager + "," + SystemRoles.ManagingDirector)]
        public async Task<IActionResult> GetEvaluations([FromQuery] int? eventId = null)
        {
            var evaluations = await _context.Evaluations.AsNoTracking()
                .Where(e => !eventId.HasValue || e.EventId == eventId)
                .OrderByDescending(e => e.SubmittedAt)
                .ToListAsync();
            return Ok(evaluations);
        }

        private static bool ValidRatings(EvaluationDto dto)
        {
            var fivePoint = new[]
            {
                dto.OverallExperience, dto.EventOrganisation, dto.RegistrationProcess,
                dto.VenueFacilities, dto.ProgrammeContent, dto.TimeManagement,
                dto.NetworkingOpportunities, dto.RelevanceOfTopics, dto.ValueForMoney,
                dto.InspiredLeadership, dto.GainedBusinessInsights, dto.LearnedApplyStrategies,
                dto.EncouragedInnovation, dto.ExpandedNetwork, dto.MotivatedLegacy,
                dto.NetworkingRating
            };
            return fivePoint.All(value => value is >= 1 and <= 5) && dto.RecommendScore is >= 0 and <= 10;
        }
    }
}
