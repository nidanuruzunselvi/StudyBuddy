using System.ComponentModel.DataAnnotations;

namespace StudyBuddy.Models
{
    public class Schedule
    {
        public int Id { get; set; }
        public int InstructorProfileId { get; set; }
        public InstructorProfile? InstructorProfile { get; set; }

        [Required]
        public DateTime AvailableDate { get; set; }

        [Required]
        public string StartTime { get; set; } = string.Empty;

        [Required]
        public string EndTime { get; set; } = string.Empty;

        public string Format { get; set; } = "Online";

        public bool IsBooked { get; set; } = false;
    }
}