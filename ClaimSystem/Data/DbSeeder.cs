using Microsoft.AspNetCore.Identity;
using ClaimSystem.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;

namespace ClaimSystem.Data
{
    public class DbSeeder
    {
        public static async Task Initialize(IServiceProvider serviceProvider, IConfiguration configuration)
        {
            using var context = new ApplicationDbContext(
                serviceProvider.GetRequiredService<DbContextOptions<ApplicationDbContext>>());

            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            // Create roles
            string[] roleNames = { "Admin", "Lecturer", "Coordinator", "Manager", "HR" };

            foreach (var roleName in roleNames)
            {
                var roleExist = await roleManager.RoleExistsAsync(roleName);
                if (!roleExist)
                {
                    await roleManager.CreateAsync(new IdentityRole(roleName));
                }
            }

            // Create admin user
            var adminUser = new ApplicationUser
            {
                UserName = "admin@claims.com",
                Email = "admin@claims.com",
                FullName = "System Administrator",
                Role = "Admin",
                EmailConfirmed = true
            };

            var adminExists = await userManager.FindByEmailAsync(adminUser.Email);
            if (adminExists == null)
            {
                var createAdmin = await userManager.CreateAsync(adminUser, "Admin123!");
                if (createAdmin.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }
            }

            // Create sample lecturers in database
            if (!context.Lecturers.Any())
            {
                var lecturers = new[]
                {
                    new Lecturer
                    {
                        LecturerId = "LEC001",
                        FullName = "Dr. John Smith",
                        Email = "lecturer@claims.com", // This matches the login email
                        HourlyRate = 250.00m,
                        Department = "Computer Science",
                        PhoneNumber = "+27111234567",
                        IsActive = true,
                        DateCreated = DateTime.UtcNow
                    },
                    new Lecturer
                    {
                        LecturerId = "LEC002",
                        FullName = "Prof. Sarah Johnson",
                        Email = "sarah.johnson@university.com",
                        HourlyRate = 300.00m,
                        Department = "Information Technology",
                        PhoneNumber = "+27111234568",
                        IsActive = true,
                        DateCreated = DateTime.UtcNow
                    },
                    new Lecturer
                    {
                        LecturerId = "LEC003",
                        FullName = "Dr. Michael Brown",
                        Email = "michael.brown@university.com",
                        HourlyRate = 275.00m,
                        Department = "Software Engineering",
                        PhoneNumber = "+27111234569",
                        IsActive = true,
                        DateCreated = DateTime.UtcNow
                    }
                };

                context.Lecturers.AddRange(lecturers);
                await context.SaveChangesAsync();
            }

            // Create sample claims for testing
            if (!context.Claims.Any())
            {
                var lecturer = await context.Lecturers.FirstOrDefaultAsync(l => l.Email == "lecturer@claims.com");
                if (lecturer != null)
                {
                    var claims = new[]
                    {
                        new Models.Claim
                        {
                            LecturerId = lecturer.Id,
                            HoursWorked = 40,
                            HourlyRate = lecturer.HourlyRate,
                            TotalAmount = 40 * lecturer.HourlyRate,
                            Status = "Submitted",
                            ClaimMonth = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1),
                            SubmittedDate = DateTime.Now.AddDays(-5),
                            WorkDescription = "Lecture delivery and student consultations"
                        },
                        new Models.Claim
                        {
                            LecturerId = lecturer.Id,
                            HoursWorked = 35,
                            HourlyRate = lecturer.HourlyRate,
                            TotalAmount = 35 * lecturer.HourlyRate,
                            Status = "Approved",
                            ClaimMonth = new DateTime(DateTime.Now.Year, DateTime.Now.Month - 1, 1),
                            SubmittedDate = DateTime.Now.AddDays(-35),
                            ApprovedBy = "Coordinator User",
                            ApprovedDate = DateTime.Now.AddDays(-30),
                            WorkDescription = "Course development and marking"
                        },
                        new Models.Claim
                        {
                            LecturerId = lecturer.Id,
                            HoursWorked = 45,
                            HourlyRate = lecturer.HourlyRate,
                            TotalAmount = 45 * lecturer.HourlyRate,
                            Status = "Rejected",
                            ClaimMonth = new DateTime(DateTime.Now.Year, DateTime.Now.Month - 2, 1),
                            SubmittedDate = DateTime.Now.AddDays(-65),
                            RejectionReason = "Hours exceed maximum allowed",
                            WorkDescription = "Research and development"
                        }
                    };

                    context.Claims.AddRange(claims);
                    await context.SaveChangesAsync();
                }
            }

            // Create role-specific users for testing
            await CreateRoleUser(userManager, "lecturer@claims.com", "Dr. John Smith", "Lecturer", "Lecturer123!");
            await CreateRoleUser(userManager, "coordinator@claims.com", "Coordinator User", "Coordinator", "Coordinator123!");
            await CreateRoleUser(userManager, "manager@claims.com", "Manager User", "Manager", "Manager123!");
            await CreateRoleUser(userManager, "hr@claims.com", "HR User", "HR", "Hr123!");
        }

        private static async Task CreateRoleUser(UserManager<ApplicationUser> userManager,
            string email, string fullName, string role, string password)
        {
            var userExists = await userManager.FindByEmailAsync(email);
            if (userExists == null)
            {
                var user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FullName = fullName,
                    Role = role,
                    EmailConfirmed = true
                };

                var createUser = await userManager.CreateAsync(user, password);
                if (createUser.Succeeded)
                {
                    await userManager.AddToRoleAsync(user, role);
                    Console.WriteLine($"Created user: {email} with role: {role}");
                }
                else
                {
                    Console.WriteLine($"Failed to create user {email}: {string.Join(", ", createUser.Errors)}");
                }
            }
        }
    }
}