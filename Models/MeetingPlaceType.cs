using System.ComponentModel.DataAnnotations;

namespace StudyBuddy.Models
{
    // Represents a safe public meeting place category for in-person lessons
    public class MeetingPlaceType
    {
        // Primary key for the meeting place type
        public int Id { get; set; }

        // Name of the meeting place category (e.g., Library, Study Center)
        [Required(ErrorMessage = "Meeting place type is required.")]
        [StringLength(60)]
        public string Name { get; set; } = string.Empty;
    }
}