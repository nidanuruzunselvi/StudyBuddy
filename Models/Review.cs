using System.ComponentModel.DataAnnotations;

namespace StudyBuddy.Models
{
    //represents a student review for a finished lesson
    public class Review
    {
        public int Id { get; set; }

        //Linked appointment id and navigation property.
        public int AppointmentId { get; set; }
        public Appointment? Appointment { get; set; }

        //student who wrote the review
        public int StudentId { get; set; }
        public AppUser? Student { get; set; }

        // instructor profile that receives the review
        public int InstructorProfileId { get; set; }
        public InstructorProfile? InstructorProfile { get; set; }

        //rating score from 1 to 5 stars.
        [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5.")]
        public int Rating { get; set; }

        //comma-separated tags selected by the student
        public string? SelectedTags { get; set; }

        //review comment text
        [Required(ErrorMessage = "Comment cannot be empty.")]
        public string Comment { get; set; } = string.Empty;

        // date and time when the review was created.
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}