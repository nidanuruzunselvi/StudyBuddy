namespace StudyBuddy.Models
{
    // Represents a student's favorited instructor record
    public class Favorite
    {
        // Primary key for the favorite record
        public int Id { get; set; }

        // Foreign key and navigation property for the student who favorited the instructor
        public int StudentId { get; set; }
        public AppUser? Student { get; set; }

        // Foreign key and navigation property for the favorited instructor profile
        public int InstructorProfileId { get; set; }
        public InstructorProfile? InstructorProfile { get; set; }
        
        // Date and time when the instructor was added to favorites
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}