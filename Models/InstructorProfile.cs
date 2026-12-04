using System.ComponentModel.DataAnnotations;

namespace StudyBuddy.Models
{
    public class InstructorProfile
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public AppUser? User { get; set; }

        [Required(ErrorMessage = "Üniversite adı zorunludur.")]
        public string University { get; set; } = string.Empty;

        [Required(ErrorMessage = "Bölüm adı zorunludur.")]
        public string Department { get; set; } = string.Empty;

        [Required(ErrorMessage = "Sınıf bilgisi zorunludur.")]
        public string ClassYear { get; set; } = string.Empty;

        public string? Bio { get; set; }
        public string? StrongSubjects { get; set; }

        
        public string TeachingFormat { get; set; } = "Her İkisi";
        public string? StudentDocumentPath { get; set; }
        public bool IsEmailVerified { get; set; } = true;

        public double AverageRating { get; set; } = 0;
        public int CompletedLessonsCount { get; set; } = 0;

        public ICollection<Course> Courses { get; set; } = new List<Course>();
        public ICollection<Schedule> Schedules { get; set; } = new List<Schedule>();
        public ICollection<Review> Reviews { get; set; } = new List<Review>();
        public ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();
    }
}