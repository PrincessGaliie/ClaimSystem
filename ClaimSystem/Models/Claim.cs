using ClaimSystem.Data;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ClaimSystem.Models
{
    public class Claim
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Display(Name = "Claim Reference")]
        public string ClaimReference { get; set; } = GenerateClaimReference();

        [Required]
        [Display(Name = "Lecturer")]
        public int LecturerId { get; set; }

        [ForeignKey("LecturerId")]
        public virtual Lecturer Lecturer { get; set; } = null!;

        [Required]
        [Display(Name = "Claim Month")]
        [DataType(DataType.Date)]
        public DateTime ClaimMonth { get; set; } = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);

        [Required]
        [Display(Name = "Hours Worked")]
        [Range(0.1, 160, ErrorMessage = "Hours worked must be between 0.1 and 160")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal HoursWorked { get; set; }

        [Required]
        [Display(Name = "Hourly Rate")]
        [Range(0.01, 1000, ErrorMessage = "Hourly rate must be between 0.01 and 1000")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal HourlyRate { get; set; }

        [Required]
        [Display(Name = "Total Amount")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        [Required]
        [Display(Name = "Status")]
        public string Status { get; set; } = "Submitted";

        [Display(Name = "Submitted Date")]
        public DateTime SubmittedDate { get; set; } = DateTime.UtcNow;

        [Display(Name = "Approved By")]
        public string? ApprovedBy { get; set; }

        [Display(Name = "Approved Date")]
        public DateTime? ApprovedDate { get; set; }

        [Display(Name = "Rejection Reason")]
        [StringLength(500)]
        public string? RejectionReason { get; set; }

        [Display(Name = "Processed By HR")]
        public string? ProcessedByHR { get; set; }

        [Display(Name = "Processed Date")]
        public DateTime? ProcessedDate { get; set; }

        [Display(Name = "Payment Date")]
        public DateTime? PaymentDate { get; set; }

        [Display(Name = "Comments")]
        [StringLength(1000)]
        public string? Comments { get; set; }

        [Display(Name = "Supporting Documents")]
        public string? DocumentPaths { get; set; }

        [Display(Name = "Work Description")]
        [StringLength(500)]
        public string? WorkDescription { get; set; }

        [Display(Name = "Coordinator Approval")]
        public bool CoordinatorApproved { get; set; }

        [Display(Name = "Manager Approval")]
        public bool ManagerApproved { get; set; }

        [Display(Name = "Coordinator Comments")]
        public string? CoordinatorComments { get; set; }

        [Display(Name = "Manager Comments")]
        public string? ManagerComments { get; set; }

        // Constructor
        public Claim()
        {
            // No need to initialize here - EF will handle it
        }

        // Automation: Auto-calculate total amount before saving
        public void CalculateTotalAmount()
        {
            TotalAmount = HoursWorked * HourlyRate;
        }

        // Automation: Validate claim before submission
        public List<string> ValidateClaim()
        {
            var errors = new List<string>();

            if (HoursWorked <= 0)
                errors.Add("Hours worked must be greater than 0");

            if (HourlyRate <= 0)
                errors.Add("Hourly rate must be greater than 0");

            if (HoursWorked > 160)
                errors.Add("Hours worked cannot exceed 160 per month");

            if (TotalAmount <= 0)
                errors.Add("Total amount must be greater than 0");

            return errors;
        }

        // Automation: Auto-approval rules for small claims
        public bool CanAutoApprove()
        {
            return TotalAmount <= 5000 && HoursWorked <= 80;
        }

        // Enhanced automation: Comprehensive validation
        public Dictionary<string, string> EnhancedValidateClaim()
        {
            var errors = new Dictionary<string, string>();

            if (HoursWorked <= 0)
                errors["HoursWorked"] = "Hours worked must be greater than 0";
            else if (HoursWorked > 160)
                errors["HoursWorked"] = "Hours worked cannot exceed 160 per month";
            else if (HoursWorked < 0.5m)
                errors["HoursWorked"] = "Minimum hours worked is 0.5";

            if (HourlyRate <= 0)
                errors["HourlyRate"] = "Hourly rate must be greater than 0";
            else if (HourlyRate > 1000)
                errors["HourlyRate"] = "Hourly rate cannot exceed R1000 per hour";

            if (TotalAmount <= 0)
                errors["TotalAmount"] = "Total amount must be greater than 0";

            if (ClaimMonth > DateTime.Now)
                errors["ClaimMonth"] = "Claim month cannot be in the future";
            else if (ClaimMonth < DateTime.Now.AddMonths(-12))
                errors["ClaimMonth"] = "Claims cannot be older than 12 months";

            return errors;
        }

        // Enhanced automation: Smart calculation with overtime
        public void CalculateTotalWithOvertime()
        {
            decimal baseHours = Math.Min(HoursWorked, 40);
            decimal overtimeHours = Math.Max(HoursWorked - 40, 0);
            decimal overtimeRate = HourlyRate * 1.5m;

            TotalAmount = (baseHours * HourlyRate) + (overtimeHours * overtimeRate);
        }

        // Enhanced automation: Check for duplicate claims
        public bool HasDuplicateClaim(ApplicationDbContext context, int lecturerId)
        {
            return context.Claims.Any(c =>
                c.LecturerId == lecturerId &&
                c.ClaimMonth.Month == ClaimMonth.Month &&
                c.ClaimMonth.Year == ClaimMonth.Year &&
                c.Id != Id);
        }

        // Enhanced automation: Get claim insights
        public string GetClaimInsights()
        {
            var insights = new List<string>();

            if (HoursWorked > 40)
                insights.Add($"Includes {HoursWorked - 40} overtime hours");

            if (TotalAmount > 5000)
                insights.Add("Requires manager approval");

            if (HoursWorked < 10)
                insights.Add("Low hours - consider combining with future claims");

            return string.Join("; ", insights);
        }

        // Automation: Generate unique claim reference
        private static string GenerateClaimReference()
        {
            return $"CLM-{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString().Substring(0, 8).ToUpper()}";
        }
    }
}