using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClaimSystem.Data;
using ClaimSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;

namespace ClaimSystem.Controllers
{
    [Authorize(Roles = "Lecturer")]
    public class ClaimsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public ClaimsController(ApplicationDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        // GET: My Claims
        public async Task<IActionResult> Index()
        {
            var lecturerEmail = User.Identity?.Name;
            if (lecturerEmail != null)
            {
                var claims = await _context.Claims
                    .Include(c => c.Lecturer)
                    .Where(c => c.Lecturer.Email == lecturerEmail)
                    .OrderByDescending(c => c.SubmittedDate)
                    .ToListAsync();

                return View(claims);
            }
            return View(new List<Claim>());
        }

        // GET: Create Claim
        public IActionResult Create()
        {
            var lecturerEmail = User.Identity?.Name;
            if (lecturerEmail != null)
            {
                var lecturer = _context.Lecturers.FirstOrDefault(l => l.Email == lecturerEmail);
                if (lecturer != null)
                {
                    ViewBag.HourlyRate = lecturer.HourlyRate;
                    ViewBag.LecturerName = lecturer.FullName;
                    ViewBag.DefaultRate = lecturer.HourlyRate;

                    return View();
                }
            }

            ViewBag.HourlyRate = 0;
            ViewBag.DefaultRate = 0;
            return View();
        }

        // POST: Create Claim
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Models.Claim claim, IFormFile? supportingDocument)
        {
            // Enhanced automation: Client-side validation backup
            var enhancedErrors = claim.EnhancedValidateClaim();
            foreach (var error in enhancedErrors)
            {
                ModelState.AddModelError(error.Key, error.Value);
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Get lecturer
                    var lecturerEmail = User.Identity?.Name;
                    if (lecturerEmail == null)
                    {
                        ModelState.AddModelError("", "User not authenticated.");
                        return View(claim);
                    }

                    var lecturer = await _context.Lecturers
                        .FirstOrDefaultAsync(l => l.Email == lecturerEmail);

                    if (lecturer == null)
                    {
                        ModelState.AddModelError("", "Lecturer profile not found.");
                        return View(claim);
                    }

                    // Enhanced automation: Check for duplicate claims
                    if (claim.HasDuplicateClaim(_context, lecturer.Id))
                    {
                        ModelState.AddModelError("ClaimMonth", "A claim already exists for this month.");
                        ViewBag.HourlyRate = lecturer.HourlyRate;
                        ViewBag.DefaultRate = lecturer.HourlyRate;
                        return View(claim);
                    }

                    // Set lecturer info
                    claim.LecturerId = lecturer.Id;

                    // Enhanced automation: Use lecturer's rate unless manually overridden
                    if (claim.HourlyRate == 0)
                        claim.HourlyRate = lecturer.HourlyRate;

                    // Enhanced automation: Smart calculation with overtime
                    claim.CalculateTotalWithOvertime();

                    // Enhanced automation: File upload with validation
                    if (supportingDocument != null && supportingDocument.Length > 0)
                    {
                        var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads");
                        if (!Directory.Exists(uploadsFolder))
                            Directory.CreateDirectory(uploadsFolder);

                        var uniqueFileName = $"{Guid.NewGuid()}_{DateTime.Now:yyyyMMdd}_{supportingDocument.FileName}";
                        var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await supportingDocument.CopyToAsync(stream);
                        }

                        claim.DocumentPaths = $"/uploads/{uniqueFileName}";
                    }

                    // Set default values
                    claim.Status = "Submitted";
                    claim.SubmittedDate = DateTime.Now;

                    // Enhanced automation: Add claim insights
                    claim.Comments = $"Insights: {claim.GetClaimInsights()}. " + (claim.Comments ?? "");

                    _context.Add(claim);
                    await _context.SaveChangesAsync();

                    TempData["Success"] = $"Claim submitted successfully! {claim.GetClaimInsights()}";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error saving claim: {ex.Message}");
                }
            }

            // Enhanced automation: Preserve view data on error
            var currentLecturerEmail = User.Identity?.Name;
            if (currentLecturerEmail != null)
            {
                var currentLecturer = _context.Lecturers.FirstOrDefault(l => l.Email == currentLecturerEmail);
                ViewBag.HourlyRate = currentLecturer?.HourlyRate ?? 0;
                ViewBag.DefaultRate = currentLecturer?.HourlyRate ?? 0;
            }
            else
            {
                ViewBag.HourlyRate = 0;
                ViewBag.DefaultRate = 0;
            }

            return View(claim);
        }

        // GET: Claim Details
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var lecturerEmail = User.Identity?.Name;
            if (lecturerEmail == null)
            {
                return NotFound();
            }

            var claim = await _context.Claims
                .Include(c => c.Lecturer)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (claim == null || claim.Lecturer.Email != lecturerEmail)
            {
                return NotFound();
            }

            return View(claim);
        }

        // DEBUG: Check claims data
        public async Task<IActionResult> DebugClaims()
        {
            var lecturerEmail = User.Identity?.Name;
            ViewBag.LecturerEmail = lecturerEmail;

            if (lecturerEmail != null)
            {
                var lecturer = await _context.Lecturers
                    .FirstOrDefaultAsync(l => l.Email == lecturerEmail);
                ViewBag.LecturerId = lecturer?.Id;
                ViewBag.LecturerName = lecturer?.FullName;

                var claims = await _context.Claims
                    .Include(c => c.Lecturer)
                    .Where(c => c.Lecturer.Email == lecturerEmail)
                    .ToListAsync();

                ViewBag.ClaimsCount = claims.Count;
                ViewBag.Claims = claims;
            }

            return View();
        }
    }
}