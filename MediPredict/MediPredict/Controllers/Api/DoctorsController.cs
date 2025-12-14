using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MediPredict.Data.DatabaseContext;
using MediPredict.Services.Interfaces;
using MediPredict.Data.Models;
using MediPredict.Data.ViewModels;
using MediPredict.Data.Enums;
using MediPredict.Helpers;
using MediPredict.Attributes;

namespace MediPredict.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    public class DoctorsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IDoctorService _doctorService;
        private readonly ILogger<DoctorsController> _logger;

        public DoctorsController(ApplicationDbContext context, IDoctorService doctorService, ILogger<DoctorsController> logger)
        {
            _context = context;
            _doctorService = doctorService;
            _logger = logger;
        }

        [HttpGet]
        [RequirePermission("ViewDoctors")]
        public async Task<ActionResult<ApiResponse<object>>> GetDoctors(
            [FromQuery] string? specialization = null,
            [FromQuery] string? name = null,
            [FromQuery] bool? isVerified = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 12)
        {
            try
            {
                var query = _context.Doctors
                    .Include(d => d.User)
                    .Where(d => d.IsVerified && d.User.IsActive)
                    .AsQueryable();

                // Apply filters
                if (!string.IsNullOrEmpty(specialization))
                {
                    query = query.Where(d => d.Specialization.Contains(specialization));
                }

                if (!string.IsNullOrEmpty(name))
                {
                    query = query.Where(d => d.User.FirstName.Contains(name) || d.User.LastName.Contains(name));
                }

                if (isVerified.HasValue)
                {
                    query = query.Where(d => d.IsVerified == isVerified.Value);
                }

                var totalCount = await query.CountAsync();

                var doctors = await query
                    .OrderBy(d => d.Specialization)
                    .ThenBy(d => d.User.LastName)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                var doctorProfiles = doctors.Select(d => new DoctorProfileViewModel
                {
                    DoctorId = d.Id,
                    UserId = d.UserId.ToString(),
                    FullName = $"{d.User.FirstName} {d.User.LastName}",
                    Email = d.User.Email,
                    PhoneNumber = d.User.PhoneNumber ?? "",
                    Specialization = d.Specialization,
                    Qualifications = d.Qualifications,
                    Experience = d.Experience,
                    LicenseNumber = d.LicenseNumber,
                    IsVerified = d.IsVerified,
                    ConsultationFee = d.ConsultationFee,
                    Bio = d.Bio,
                    Address = d.User.Address,
                    ProfilePicture = d.User.ProfilePicture,
                    AvailableDays = string.IsNullOrEmpty(d.AvailableDays)
                        ? new List<string>()
                        : d.AvailableDays.Split(',').Select(day => day.Trim()).ToList(),
                    AvailableTimeStart = d.AvailableTimeStart?.ToString(@"hh\:mm"),
                    AvailableTimeEnd = d.AvailableTimeEnd?.ToString(@"hh\:mm"),
                    AverageRating = 4.5,
                    TotalReviews = 0,
                    TotalPatients = _context.Appointments.Where(a => a.DoctorId == d.Id).Select(a => a.PatientId).Distinct().Count(),
                    CompletedConsultations = _context.Appointments.Count(a => a.DoctorId == d.Id && a.Status == AppointmentStatus.Completed)
                }).ToList();

                return Ok(new ApiResponse<object>
                {
                    Success = true,
                    Message = "Doctors retrieved successfully",
                    Data = new
                    {
                        doctors = doctorProfiles,
                        totalCount,
                        currentPage = page,
                        pageSize,
                        totalPages = (int)Math.Ceiling((double)totalCount / pageSize)
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving doctors");
                return StatusCode(500, new ApiResponse<object>
                {
                    Success = false,
                    Message = "An error occurred while retrieving doctors"
                });
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<ApiResponse<DoctorProfileViewModel>>> GetDoctor(Guid id)
        {
            try
            {
                var doctor = await _context.Doctors
                    .Include(d => d.User)
                    .FirstOrDefaultAsync(d => d.Id == id);

                if (doctor == null)
                {
                    return NotFound(new ApiResponse<DoctorProfileViewModel>
                    {
                        Success = false,
                        Message = "Doctor not found"
                    });
                }

                var profile = new DoctorProfileViewModel
                {
                    DoctorId = doctor.Id,
                    UserId = doctor.UserId.ToString(),
                    FullName = $"{doctor.User.FirstName} {doctor.User.LastName}",
                    Email = doctor.User.Email,
                    PhoneNumber = doctor.User.PhoneNumber ?? "",
                    Specialization = doctor.Specialization,
                    Qualifications = doctor.Qualifications,
                    Experience = doctor.Experience,
                    LicenseNumber = doctor.LicenseNumber,
                    IsVerified = doctor.IsVerified,
                    ConsultationFee = doctor.ConsultationFee,
                    Bio = doctor.Bio,
                    Address = doctor.User.Address,
                    ProfilePicture = doctor.User.ProfilePicture,
                    AvailableDays = string.IsNullOrEmpty(doctor.AvailableDays)
                        ? new List<string>()
                        : doctor.AvailableDays.Split(',').Select(day => day.Trim()).ToList(),
                    AvailableTimeStart = doctor.AvailableTimeStart?.ToString(@"hh\:mm"),
                    AvailableTimeEnd = doctor.AvailableTimeEnd?.ToString(@"hh\:mm"),
                    AverageRating = 4.5,
                    TotalReviews = 0,
                    TotalPatients = await _context.Appointments.Where(a => a.DoctorId == id).Select(a => a.PatientId).Distinct().CountAsync(),
                    CompletedConsultations = await _context.Appointments.CountAsync(a => a.DoctorId == id && a.Status == AppointmentStatus.Completed)
                };

                return Ok(new ApiResponse<DoctorProfileViewModel>
                {
                    Success = true,
                    Message = "Doctor retrieved successfully",
                    Data = profile
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving doctor {Id}", id);
                return StatusCode(500, new ApiResponse<DoctorProfileViewModel>
                {
                    Success = false,
                    Message = "An error occurred while retrieving doctor"
                });
            }
        }

        [HttpGet("specializations")]
        public async Task<ActionResult<ApiResponse<List<string>>>> GetSpecializations()
        {
            try
            {
                var specializations = await _context.Doctors
                    .Where(d => d.IsVerified)
                    .Select(d => d.Specialization)
                    .Distinct()
                    .OrderBy(s => s)
                    .ToListAsync();

                return Ok(new ApiResponse<List<string>>
                {
                    Success = true,
                    Message = "Specializations retrieved successfully",
                    Data = specializations
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving specializations");
                return StatusCode(500, new ApiResponse<List<string>>
                {
                    Success = false,
                    Message = "An error occurred while retrieving specializations"
                });
            }
        }
    }
}