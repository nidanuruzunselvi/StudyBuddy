using System.ComponentModel.DataAnnotations;

namespace StudyBuddy.Models
{
    // Represents a university student's instructor profile and verification details
    public class InstructorProfile
    {
        // Primary key for the instructor profile
        public int Id { get; set; }

        // Foreign key and navigation property linking to the user account
        public int UserId { get; set; }
        public AppUser? User { get; set; }

        // University where the instructor is currently studying
        [Required(ErrorMessage = "University name is required.")]
        public string University { get; set; } = string.Empty;

        // Academic department or major of the instructor
        [Required(ErrorMessage = "Department name is required.")]
        public string Department { get; set; } = string.Empty;

        // Current class year of the instructor
        [Required(ErrorMessage = "Class year is required.")]
        public string ClassYear { get; set; } = string.Empty;

        // Short biography written by the instructor
        public string? Bio { get; set; }

        // Subjects or exams the instructor specializes in
        public string? StrongSubjects { get; set; }

        // Preferred teaching format (Online, In-Person, or Both)
        public string TeachingFormat { get; set; } = "Both";

        // File path of the uploaded student verification document
        public string? StudentDocumentPath { get; set; }

        // Indicates whether the instructor's .edu.tr email is verified
        public bool IsEmailVerified { get; set; } = true;

        // Average rating calculated from student reviews
        public double AverageRating { get; set; } = 0;

        // Total number of lessons completed by the instructor
        public int CompletedLessonsCount { get; set; } = 0;

        // Courses published by the instructor
        public ICollection<Course> Courses { get; set; } = new List<Course>();

        // Available time slots created by the instructor
        public ICollection<Schedule> Schedules { get; set; } = new List<Schedule>();

        // Reviews received from students
        public ICollection<Review> Reviews { get; set; } = new List<Review>();

        // Students who added this instructor to their favorites
        public ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();
    }
}