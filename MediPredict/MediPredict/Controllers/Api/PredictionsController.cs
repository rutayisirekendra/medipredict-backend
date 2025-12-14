using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MediPredict.Data.DatabaseContext;
using MediPredict.Services.Interfaces;
using MediPredict.Data.Models;
using MediPredict.Data.ViewModels;
using MediPredict.Helpers;
using System.Text.Json;
using MediPredict.Attributes;

namespace MediPredict.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    public class PredictionsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IAIService _aiService;
        private readonly ILogger<PredictionsController> _logger;

        public PredictionsController(ApplicationDbContext context, IAIService aiService, ILogger<PredictionsController> logger)
        {
            _context = context;
            _aiService = aiService;
            _logger = logger;
        }

        [HttpPost]
        [RequirePermission("CreatePrediction")]
        public async Task<ActionResult<ApiResponse<object>>> CreatePrediction([FromBody] PredictionRequest request)
        {
            try
            {
                if (string.IsNullOrEmpty(request.UserId))
                {
                    return Unauthorized(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "User not authenticated"
                    });
                }

                var userGuid = Guid.Parse(request.UserId);
                var patient = await _context.Patients.FirstOrDefaultAsync(p => p.UserId == userGuid);
                if (patient == null)
                {
                    return NotFound(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Patient profile not found"
                    });
                }

                // Validate symptoms
                if (request.Symptoms == null || request.Symptoms.Count < 3)
                {
                    return BadRequest(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Please select at least 3 symptoms for accurate prediction"
                    });
                }

                // Create symptom entry
                var symptomEntry = new SymptomEntry
                {
                    PatientId = patient.Id,
                    SeverityLevel = CalculateSeverityLevel(request.Symptoms.Count),
                    Description = string.Join(", ", request.Symptoms),
                    CreatedAt = DateTime.UtcNow,
                    Symptoms = new List<SymptomEntrySymptom>()
                };

                _context.SymptomEntries.Add(symptomEntry);
                await _context.SaveChangesAsync();

                // Generate AI predictions
                var predictions = await _aiService.GeneratePredictionsAsync(symptomEntry.Id, request.Symptoms);

                if (predictions == null || predictions.Count == 0)
                {
                    _logger.LogWarning("No predictions generated for symptom entry {EntryId}", symptomEntry.Id);
                    return BadRequest(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Unable to generate predictions. Please try again."
                    });
                }

                // Get the prediction result
                var result = await GetPredictionResult(symptomEntry.Id);

                return Ok(new ApiResponse<object>
                {
                    Success = true,
                    Message = "Prediction generated successfully",
                    Data = result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating prediction");
                return StatusCode(500, new ApiResponse<object>
                {
                    Success = false,
                    Message = "An error occurred while processing symptoms"
                });
            }
        }

        [HttpGet("{entryId}")]
        public async Task<ActionResult<ApiResponse<object>>> GetPrediction(Guid entryId)
        {
            try
            {
                var result = await GetPredictionResult(entryId);

                if (result == null)
                {
                    return NotFound(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Prediction not found"
                    });
                }

                return Ok(new ApiResponse<object>
                {
                    Success = true,
                    Message = "Prediction retrieved successfully",
                    Data = result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving prediction {EntryId}", entryId);
                return StatusCode(500, new ApiResponse<object>
                {
                    Success = false,
                    Message = "An error occurred while retrieving prediction"
                });
            }
        }

        [HttpGet("history/{userId}")]
        public async Task<ActionResult<ApiResponse<object>>> GetPredictionHistory(string userId)
        {
            try
            {
                var userGuid = Guid.Parse(userId);
                var patient = await _context.Patients.FirstOrDefaultAsync(p => p.UserId == userGuid);
                if (patient == null)
                {
                    return NotFound(new ApiResponse<object>
                    {
                        Success = false,
                        Message = "Patient profile not found"
                    });
                }

                var predictions = await _context.SymptomEntries
                    .Include(s => s.AIPredictions)
                        .ThenInclude(ap => ap.Disease)
                    .Where(s => s.PatientId == patient.Id)
                    .OrderByDescending(s => s.CreatedAt)
                    .ToListAsync();

                var history = predictions.Select(p =>
                {
                    var topPrediction = p.AIPredictions.OrderByDescending(ap => ap.Probability).FirstOrDefault();
                    return new
                    {
                        id = p.Id,
                        date = p.CreatedAt,
                        primaryDisease = topPrediction?.Disease?.Name ?? "Unknown",
                        confidence = (double)(topPrediction?.Probability ?? 0),
                        symptomsCount = p.Symptoms?.Count ?? 0,
                        severityLevel = p.SeverityLevel
                    };
                }).ToList();

                return Ok(new ApiResponse<object>
                {
                    Success = true,
                    Message = "Prediction history retrieved successfully",
                    Data = history
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving prediction history for user {UserId}", userId);
                return StatusCode(500, new ApiResponse<object>
                {
                    Success = false,
                    Message = "An error occurred while retrieving prediction history"
                });
            }
        }

        private async Task<object?> GetPredictionResult(Guid entryId)
        {
            var symptomEntry = await _context.SymptomEntries
                .Include(s => s.AIPredictions)
                    .ThenInclude(ap => ap.Disease)
                .FirstOrDefaultAsync(s => s.Id == entryId);

            if (symptomEntry == null)
                return null;

            var predictions = symptomEntry.AIPredictions.OrderByDescending(ap => ap.Probability).ToList();
            var topPrediction = predictions.FirstOrDefault();

            if (topPrediction == null)
                return null;

            var urgencyLevel = CalculateUrgencyLevel((double)topPrediction.Probability, symptomEntry.SeverityLevel);

            return new
            {
                id = symptomEntry.Id,
                predictionId = Guid.NewGuid().ToString(),
                timestamp = symptomEntry.CreatedAt,
                primaryDisease = topPrediction.Disease.Name,
                confidence = (double)topPrediction.Probability,
                symptomsCount = symptomEntry.Symptoms?.Count ?? 0,
                urgencyLevel,
                allProbabilities = predictions.Select(ap => new
                {
                    diseaseName = ap.Disease.Name,
                    probability = (double)ap.Probability,
                    description = ap.Disease.Description
                }).ToList(),
                recommendations = new List<string>
                {
                    urgencyLevel == "High" || urgencyLevel == "Critical" 
                        ? "Seek immediate medical attention" 
                        : "Consult with a healthcare professional",
                    "Book an appointment with a specialist",
                    "Monitor symptoms and keep a health diary",
                    "Follow general health and wellness guidelines"
                },
                disclaimer = "This AI prediction is for informational purposes only and should not replace professional medical advice."
            };
        }

        private int CalculateSeverityLevel(int symptomCount)
        {
            if (symptomCount >= 15) return 5; // Critical
            if (symptomCount >= 10) return 4; // High
            if (symptomCount >= 6) return 3; // Medium
            if (symptomCount >= 3) return 2; // Low-Medium
            return 1; // Low
        }

        private string CalculateUrgencyLevel(double confidence, int severityLevel)
        {
            if (confidence >= 80 && severityLevel >= 4) return "Critical";
            if (confidence >= 70 && severityLevel >= 3) return "High";
            if (confidence >= 60 || severityLevel >= 2) return "Medium";
            return "Low";
        }

        private int GetSymptomsCount(string symptomsJson)
        {
            try
            {
                var symptoms = JsonSerializer.Deserialize<List<string>>(symptomsJson);
                return symptoms?.Count ?? 0;
            }
            catch
            {
                return 0;
            }
        }
    }

    public class PredictionRequest
    {
        public string UserId { get; set; } = string.Empty;
        public List<string> Symptoms { get; set; } = new();
        public string? AdditionalNotes { get; set; }
    }
}
