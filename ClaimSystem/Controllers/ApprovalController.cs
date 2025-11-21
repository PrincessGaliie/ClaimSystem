using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClaimSystem.Data;
using ClaimSystem.Models;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace ClaimSystem.Controllers
{
    [Authorize(Roles = "Coordinator,Manager")]
    public class ApprovalController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ApprovalController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Pending claims for approval
        public async Task<IActionResult> Index()
        {
            var pendingClaims = await _context.Claims
                .Include(c => c.Lecturer)
                .Where(c => c.Status == "Submitted")
                .OrderBy(c => c.SubmittedDate)
                .ToListAsync();

            return View(pendingClaims);
        }

        // GET: Approved claims
        public async Task<IActionResult> Approved()
        {
            var approvedClaims = await _context.Claims
                .Include(c => c.Lecturer)
                .Where(c => c.Status == "Approved" || c.Status == "Coordinator Approved")
                .OrderByDescending(c => c.ApprovedDate)
                .ToListAsync();

            return View(approvedClaims);
        }

        // POST: Approve claim
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id, string comments)
        {
            var claim = await _context.Claims
                .Include(c => c.Lecturer)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (claim == null)
            {
                return NotFound();
            }

            var currentUser = User.Identity?.Name;
            var userRole = User.IsInRole("Coordinator") ? "Coordinator" : "Manager";

            // Automation: Apply approval rules
            if (userRole == "Coordinator")
            {
                claim.CoordinatorApproved = true;
                claim.CoordinatorComments = comments;
                claim.Status = "Coordinator Approved";

                // Auto-approval for small claims
                if (claim.CanAutoApprove())
                {
                    claim.ManagerApproved = true;
                    claim.ManagerComments = "Auto-approved: Meets criteria";
                    claim.Status = "Approved";
                    claim.ApprovedBy = "System (Auto-approval)";
                }
                else
                {
                    claim.ApprovedBy = currentUser;
                }
            }
            else if (userRole == "Manager")
            {
                claim.ManagerApproved = true;
                claim.ManagerComments = comments;
                claim.Status = "Approved";
                claim.ApprovedBy = currentUser;
            }

            claim.ApprovedDate = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Claim {claim.ClaimReference} has been approved!";
            return RedirectToAction(nameof(Index));
        }

        // POST: Reject claim
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id, string rejectionReason)
        {
            var claim = await _context.Claims.FindAsync(id);
            if (claim == null)
            {
                return NotFound();
            }

            claim.Status = "Rejected";
            claim.RejectionReason = rejectionReason;
            claim.ApprovedDate = DateTime.Now;
            claim.ApprovedBy = User.Identity?.Name;

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Claim {claim.ClaimReference} has been rejected.";
            return RedirectToAction(nameof(Index));
        }

        // GET: Claim details for review
        public async Task<IActionResult> Details(int id)
        {
            var claim = await _context.Claims
                .Include(c => c.Lecturer)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (claim == null)
            {
                return NotFound();
            }

            return View(claim);
        }
    }
}