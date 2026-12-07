using Microsoft.EntityFrameworkCore;
using StudyBuddy.Models;

namespace StudyBuddy.Data
{
    // Provides initial seed data for the application database
    public static class SeedData
    {
        // Initializes the database with default admin users, subjects, and meeting place types
        public static void Initialize(IServiceProvider serviceProvider)
        {
            // Resolves the database context from the service provider
            using var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
            // Applies any pending database migrations automatically
            context.Database.Migrate();

            // Checks whether any Admin user exists and adds default admin accounts if none exist
            if (!context.Users.Any(u => u.Role == "Admin"))
            {
                context.Users.AddRange(
                    new AppUser
                    {
                        FullName = "Admin 1",
                        Email = "admin1@studybuddy.com",
                        Password = "Admin123!",
                        Role = "Admin",
                        ApprovalStatus = "Approved"
                    },
                    new AppUser
                    {
                        FullName = "Admin 2",
                        Email = "admin2@studybuddy.com",
                        Password = "Admin123!",
                        Role = "Admin",
                        ApprovalStatus = "Approved"
                    },
                    new AppUser
                    {
                        FullName = "Admin 3",
                        Email = "admin3@studybuddy.com",
                        Password = "Admin123!",
                        Role = "Admin",
                        ApprovalStatus = "Approved"
                    }
                );
            }

            // Checks whether any subjects exist and populates default academic subjects if the table is empty
            if (!context.Subjects.Any())
            {
                context.Subjects.AddRange(
                    new Subject { Name = "Mathematics" },
                    new Subject { Name = "Science" },
                    new Subject { Name = "Physics" },
                    new Subject { Name = "Chemistry" },
                    new Subject { Name = "Turkish" },
                    new Subject { Name = "English" }
                );
            }

            // Checks whether any safe meeting place types exist and adds default options if the table is empty
            if (!context.MeetingPlaceTypes.Any())
            {
                context.MeetingPlaceTypes.AddRange(
                    new MeetingPlaceType { Name = "Library" },
                    new MeetingPlaceType { Name = "Culture Center" },
                    new MeetingPlaceType { Name = "Cafe" },
                    new MeetingPlaceType { Name = "Study Area" }
                );
            }

            // Saves all newly seeded records to the database
            context.SaveChanges();
        }
    }
}