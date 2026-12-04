namespace StudyBuddy.Models
{
    public class Favorite
    {
        public int Id { get; set; }

        public int StudentId { get; set; }
        public AppUser? Student { get; set; }

        public int InstructorProfileId { get; set; }
        public InstructorProfile? InstructorProfile { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}