using Microsoft.EntityFrameworkCore;
using StudyBuddy.Models;

namespace StudyBuddy.Data
{
    public static class SeedData
    {
        public static void Initialize(IServiceProvider serviceProvider)
        {
            using var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
            context.Database.Migrate();

            // 1. Üç Admin Hesabı (Sadece sistem başlangıcında tanımlanır)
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

            // 2. Hazır Branşlar
            if (!context.Subjects.Any())
            {
                context.Subjects.AddRange(
                    new Subject { Name = "Matematik" },
                    new Subject { Name = "Fen Bilimleri" },
                    new Subject { Name = "Fizik" },
                    new Subject { Name = "Kimya" },
                    new Subject { Name = "Türkçe" },
                    new Subject { Name = "İngilizce" }
                );
            }

            // 3. Güvenli Buluşma Mekan Tipleri
            if (!context.MeetingPlaceTypes.Any())
            {
                context.MeetingPlaceTypes.AddRange(
                    new MeetingPlaceType { Name = "Kütüphane" },
                    new MeetingPlaceType { Name = "Kültür Merkezi" },
                    new MeetingPlaceType { Name = "Kafe" },
                    new MeetingPlaceType { Name = "Etüt / Çalışma Alanı" }
                );
            }

            context.SaveChanges();
        }
    }
}