using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClaimSystem.Data;
using Microsoft.AspNetCore.Authorization;

namespace ClaimSystem.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            // If user is logged in, show dashboard. Otherwise show landing page.
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Dashboard");
            }

            // Show public landing page (NOT claim submission)
            return View();
        }

        [Authorize]
        public async Task<IActionResult> Dashboard()
        {
            // Get user role and show appropriate dashboard
            if (User.IsInRole("Lecturer"))
            {
                return await ShowLecturerDashboard();
            }
            else if (User.IsInRole("Coordinator") || User.IsInRole("Manager"))
            {
                return await ShowApproverDashboard();
            }
            else if (User.IsInRole("HR"))
            {
                return await ShowHRDashboard();
            }

            // Default dashboard for other roles
            return View();
        }

        private async Task<IActionResult> ShowLecturerDashboard()
        {
            var lecturerEmail = User.Identity?.Name;
            if (lecturerEmail != null)
            {
                var lecturer = await _context.Lecturers
                    .FirstOrDefaultAsync(l => l.Email == lecturerEmail);

                if (lecturer != null)
                {
                    // Get lecturer's claims with enhanced statistics
                    var claims = await _context.Claims
                        .Include(c => c.Lecturer)
                        .Where(c => c.Lecturer.Email == lecturerEmail)
                        .OrderByDescending(c => c.SubmittedDate)
                        .ToListAsync();

                    // Enhanced statistics
                    var stats = new
                    {
                        TotalClaims = claims.Count,
                        PendingClaims = claims.Count(c => c.Status == "Submitted"),
                        ApprovedClaims = claims.Count(c => c.Status == "Approved" || c.Status == "Paid"),
                        RejectedClaims = claims.Count(c => c.Status == "Rejected"),
                        TotalEarned = claims.Where(c => c.Status == "Paid").Sum(c => c.TotalAmount),
                        PendingAmount = claims.Where(c => c.Status == "Submitted" || c.Status == "Approved").Sum(c => c.TotalAmount),
                        ThisMonthClaims = claims.Count(c => c.ClaimMonth.Month == DateTime.Now.Month)
                    };

                    // Recent activity (last 5 claims)
                    var recentClaims = claims.Take(5).ToList();

                    ViewBag.Stats = stats;
                    ViewBag.RecentClaims = recentClaims;
                    ViewBag.Lecturer = lecturer;
                    ViewBag.HasClaims = claims.Any();

                    return View("LecturerDashboard");
                }
            }

            // If lecturer not found, redirect to claims to create first claim
            TempData["Info"] = "Please submit your first claim to get started!";
            return RedirectToAction("Create", "Claims");
        }

        private async Task<IActionResult> ShowApproverDashboard()
        {
            var stats = new
            {
                PendingApprovals = await _context.Claims.CountAsync(c => c.Status == "Submitted"),
                ApprovedThisMonth = await _context.Claims.CountAsync(c =>
                    (c.Status == "Approved" || c.Status == "Paid") &&
                    c.ApprovedDate.HasValue &&
                    c.ApprovedDate.Value.Month == DateTime.Now.Month),
                TotalLecturers = await _context.Lecturers.CountAsync(l => l.IsActive),
                UrgentClaims = await _context.Claims.CountAsync(c =>
                    c.Status == "Submitted" &&
                    c.SubmittedDate < DateTime.Now.AddDays(-7))
            };

            // Recent pending claims for quick action
            var recentPendingClaims = await _context.Claims
                .Include(c => c.Lecturer)
                .Where(c => c.Status == "Submitted")
                .OrderBy(c => c.SubmittedDate)
                .Take(5)
                .ToListAsync();

            ViewBag.Stats = stats;
            ViewBag.RecentPendingClaims = recentPendingClaims;
            ViewBag.UserRole = User.IsInRole("Manager") ? "Manager" : "Coordinator";

            return View("ApproverDashboard");
        }

        private async Task<IActionResult> ShowHRDashboard()
        {
            var stats = new
            {
                ApprovedClaims = await _context.Claims.CountAsync(c => c.Status == "Approved"),
                PaidClaims = await _context.Claims.CountAsync(c => c.Status == "Paid"),
                TotalLecturers = await _context.Lecturers.CountAsync(l => l.IsActive),
                TotalAmountPending = await _context.Claims
                    .Where(c => c.Status == "Approved")
                    .SumAsync(c => c.TotalAmount),
                ThisMonthPayments = await _context.Claims
                    .Where(c => c.PaymentDate.HasValue && c.PaymentDate.Value.Month == DateTime.Now.Month)
                    .SumAsync(c => c.TotalAmount)
            };

            // Recent approved claims for processing
            var recentApprovedClaims = await _context.Claims
                .Include(c => c.Lecturer)
                .Where(c => c.Status == "Approved")
                .OrderByDescending(c => c.ApprovedDate)
                .Take(5)
                .ToListAsync();

            ViewBag.Stats = stats;
            ViewBag.RecentApprovedClaims = recentApprovedClaims;

            return View("HRDashboard");
        }

        public IActionResult Privacy()
        {
            return View();
        }
    }
}