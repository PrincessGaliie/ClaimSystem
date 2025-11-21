using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClaimSystem.Data;
using ClaimSystem.Models;
using Microsoft.AspNetCore.Authorization;
using System.Text;

namespace ClaimSystem.Controllers
{
    [Authorize(Roles = "HR")]
    public class HRController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public HRController(ApplicationDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        // GET: HR Dashboard
        public async Task<IActionResult> Index()
        {
            var dashboardStats = new
            {
                TotalApprovedClaims = await _context.Claims.CountAsync(c => c.Status == "Approved"),
                TotalLecturers = await _context.Lecturers.CountAsync(l => l.IsActive),
                TotalClaimsThisMonth = await _context.Claims.CountAsync(c => c.ClaimMonth.Month == DateTime.Now.Month),
                TotalAmountPending = await _context.Claims
                    .Where(c => c.Status == "Approved")
                    .SumAsync(c => c.TotalAmount)
            };

            ViewBag.DashboardStats = dashboardStats;

            // Recent approved claims for processing
            var recentApprovedClaims = await _context.Claims
                .Include(c => c.Lecturer)
                .Where(c => c.Status == "Approved")
                .OrderByDescending(c => c.ApprovedDate)
                .Take(10)
                .ToListAsync();

            return View(recentApprovedClaims);
        }

        // GET: Manage Lecturers
        public async Task<IActionResult> Lecturers()
        {
            var lecturers = await _context.Lecturers
                .OrderBy(l => l.FullName)
                .ToListAsync();

            return View(lecturers);
        }

        // GET: Reports
        public IActionResult Reports()
        {
            return View();
        }

        // POST: Process Payment for a claim
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessPayment(int id)
        {
            var claim = await _context.Claims
                .Include(c => c.Lecturer)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (claim == null)
            {
                return NotFound();
            }

            // Automation: Process payment and update status
            claim.Status = "Paid";
            claim.ProcessedByHR = User.Identity?.Name;
            claim.ProcessedDate = DateTime.Now;
            claim.PaymentDate = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Payment processed for claim {claim.ClaimReference} - R{claim.TotalAmount} paid to {claim.Lecturer.FullName}";

            return RedirectToAction(nameof(Index));
        }

        // GET: Generate Monthly Report - POE AUTOMATION FEATURE
        public async Task<IActionResult> GenerateMonthlyReport(int month, int year)
        {
            // Automation: Generate comprehensive monthly report
            var reportDate = new DateTime(year, month, 1);

            var claims = await _context.Claims
                .Include(c => c.Lecturer)
                .Where(c => c.ClaimMonth.Month == month && c.ClaimMonth.Year == year)
                .OrderBy(c => c.Lecturer.FullName)
                .ToListAsync();

            var reportData = new
            {
                Month = reportDate.ToString("MMMM yyyy"),
                GeneratedDate = DateTime.Now,
                TotalClaims = claims.Count,
                TotalAmount = claims.Sum(c => c.TotalAmount),
                ApprovedClaims = claims.Count(c => c.Status == "Approved" || c.Status == "Paid"),
                PaidClaims = claims.Count(c => c.Status == "Paid"),
                ClaimsByStatus = claims.GroupBy(c => c.Status)
                    .Select(g => new { Status = g.Key, Count = g.Count() }),
                ClaimsByLecturer = claims.GroupBy(c => c.Lecturer.FullName)
                    .Select(g => new { Lecturer = g.Key, Total = g.Sum(c => c.TotalAmount), Count = g.Count() })
            };

            // Automation: Generate CSV report (can be extended to PDF)
            var csvContent = GenerateCsvReport(claims, reportDate);

            ViewBag.ReportData = reportData;
            ViewBag.Claims = claims;
            ViewBag.CsvContent = csvContent;

            return View("ReportResults");
        }

        // Automation: Generate CSV Report
        private string GenerateCsvReport(List<Claim> claims, DateTime reportDate)
        {
            var csv = new StringBuilder();

            // Header
            csv.AppendLine($"Monthly Claims Report - {reportDate:MMMM yyyy}");
            csv.AppendLine($"Generated on: {DateTime.Now:dd MMMM yyyy HH:mm}");
            csv.AppendLine();

            // Column headers
            csv.AppendLine("Claim Reference,Lecturer,Department,Hours Worked,Hourly Rate,Total Amount,Status,Submitted Date,Approved Date");

            // Data rows
            foreach (var claim in claims)
            {
                csv.AppendLine($"\"{claim.ClaimReference}\",\"{claim.Lecturer.FullName}\",\"{claim.Lecturer.Department}\",{claim.HoursWorked},{claim.HourlyRate},{claim.TotalAmount},\"{claim.Status}\",\"{claim.SubmittedDate:dd MMM yyyy}\",\"{claim.ApprovedDate?.ToString("dd MMM yyyy")}\"");
            }

            // Summary
            csv.AppendLine();
            csv.AppendLine($"Total Claims: {claims.Count}");
            csv.AppendLine($"Total Amount: R{claims.Sum(c => c.TotalAmount)}");
            csv.AppendLine($"Approved Claims: {claims.Count(c => c.Status == "Approved" || c.Status == "Paid")}");
            csv.AppendLine($"Paid Claims: {claims.Count(c => c.Status == "Paid")}");

            return csv.ToString();
        }

        // Download CSV Report
        public IActionResult DownloadReport(string csvContent, string fileName)
        {
            var bytes = Encoding.UTF8.GetBytes(csvContent);
            return File(bytes, "text/csv", fileName);
        }

        // GET: Lecturer Details
        public async Task<IActionResult> LecturerDetails(int id)
        {
            var lecturer = await _context.Lecturers
                .Include(l => l.Claims)
                .FirstOrDefaultAsync(l => l.Id == id);

            if (lecturer == null)
            {
                return NotFound();
            }

            return View(lecturer);
        }
    }
}