using EduFlow.Database;
using EduFlow.Models;
using Microsoft.EntityFrameworkCore;

namespace EduFlow.Database
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(EduFlowDB context)
        {
            // 1. Seed Admin User if not exists
            if (!await context.Users.AnyAsync(u => u.Role == "Admin"))
            {
                var admin = new UserModel
                {
                    Username = "admin",
                    Email = "admin@eduflow.com",
                    PasswordHash = "admin123", // Using plain text as per current implementation
                    Role = "Admin",
                    IsActive = true,
                    CreatedAt = DateTime.Now
                };
                context.Users.Add(admin);
            }

            // 2. Seed some Standards if none
            if (!await context.Standards.AnyAsync())
            {
                context.Standards.AddRange(
                    new StandardModel { Name = "10th Standard", Code = "STD-10", Description = "Secondary Education" },
                    new StandardModel { Name = "12th Standard", Code = "STD-12", Description = "Higher Secondary" }
                );
            }

            await context.SaveChangesAsync();
        }
    }
}
