using System.ComponentModel.DataAnnotations;

namespace StudyBuddy.Models
{
    public class Course
    {
        public int Id { get; set; }
        public int InstructorProfileId { get; set; }
        public InstructorProfile? InstructorProfile { get; set; }

        public int SubjectId { get; set; }
        public Subject? Subject { get; set; }

        [Required(ErrorMessage = "Ders başlığı zorunludur.")]
        [StringLength(120)]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ders açıklaması zorunludur.")]
        public string Description { get; set; } = string.Empty;

        [Required]
        public string EducationLevel { get; set; } = "Lise";

        [Required]
        public string DeliveryFormat { get; set; } = "Online";

        [Range(50, 5000, ErrorMessage = "Saatlik ücret 50 TL ile 5000 TL arasında olmalıdır.")]
        public decimal HourlyRate { get; set; }

        public bool IsActive { get; set; } = true;

        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}