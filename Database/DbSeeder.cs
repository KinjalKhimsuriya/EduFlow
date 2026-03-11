using EduFlow.Database;
using EduFlow.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

namespace EduFlow.Database
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(EduFlowDB context, IPasswordHasher<UserModel> passwordHasher)
        {
            // 1. Seed Admin User if not exists
            if (!await context.Users.AnyAsync(u => u.Role == "Admin"))
            {
                var admin = new UserModel
                {
                    Username = "admin",
                    Email = "admin@eduflow.com",
                    Role = "Admin",
                    IsActive = true,
                    CreatedAt = DateTime.Now
                };
                admin.PasswordHash = passwordHasher.HashPassword(admin, "admin123");
                context.Users.Add(admin);
                await context.SaveChangesAsync(); // Save to get Admin ID
            }
            
            // 2. Seed Standards if none
            if (!await context.Standards.AnyAsync())
            {
                context.Standards.AddRange(
                    new StandardModel { Name = "10th Standard", Code = "STD-10", Description = "Secondary Education" },
                    new StandardModel { Name = "12th Standard", Code = "STD-12", Description = "Higher Secondary" }
                );
                await context.SaveChangesAsync();
            }

            // 3. Seed Students if none
            if (!await context.Students.AnyAsync())
            {
                var std10 = await context.Standards.FirstOrDefaultAsync(s => s.Code == "STD-10");
                var std12 = await context.Standards.FirstOrDefaultAsync(s => s.Code == "STD-12");

                if (std10 != null && std12 != null)
                {
                    // Student 1
                    var user1 = new UserModel
                    {
                        Username = "student1",
                        Email = "student1@eduflow.com",
                        Role = "Student",
                        IsActive = true,
                        CreatedAt = DateTime.Now
                    };
                    user1.PasswordHash = passwordHasher.HashPassword(user1, "student123");
                    context.Users.Add(user1);
                    await context.SaveChangesAsync();

                    context.Students.Add(new StudentModel
                    {
                        UserId = user1.Id,
                        FullName = "John Doe",
                        Email = user1.Email,
                        MobileNumber = "9876543210",
                        StandardId = std10.Id,
                        Gender = "Male",
                        EnrollmentNumber = "EDU-2024-0001",
                        Status = "Active",
                        CreatedAt = DateTime.Now
                    });

                    // Student 2
                    var user2 = new UserModel
                    {
                        Username = "student2",
                        Email = "student2@eduflow.com",
                        Role = "Student",
                        IsActive = true,
                        CreatedAt = DateTime.Now
                    };
                    user2.PasswordHash = passwordHasher.HashPassword(user2, "student123");
                    context.Users.Add(user2);
                    await context.SaveChangesAsync();

                    context.Students.Add(new StudentModel
                    {
                        UserId = user2.Id,
                        FullName = "Jane Smith",
                        Email = user2.Email,
                        MobileNumber = "9876543211",
                        StandardId = std12.Id,
                        Gender = "Female",
                        EnrollmentNumber = "EDU-2024-0002",
                        Status = "Active",
                        CreatedAt = DateTime.Now
                    });

                    await context.SaveChangesAsync();
                }
            }
        }
    }
}
