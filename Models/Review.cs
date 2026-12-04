using System.ComponentModel.DataAnnotations;

namespace StudyBuddy.Models
{
    public class Review
    {
        public int Id { get; set; }

        public int AppointmentId { get; set; }
        public Appointment? Appointment { get; set; }

        public int StudentId { get; set; }
        public AppUser? Student { get; set; }

        public int InstructorProfileId { get; set; }
        public InstructorProfile? InstructorProfile { get; set; }

        [Range(1, 5, ErrorMessage = "Puan 1 ile 5 arasında olmalıdır.")]
        public int Rating { get; set; }

        public string? SelectedTags { get; set; }

        [Required(ErrorMessage = "Yorum alanı boş bırakılamaz.")]
        public string Comment { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}