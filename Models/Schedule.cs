using System.ComponentModel.DataAnnotations;

namespace StudyBuddy.Models
{
    //represents a time slot opened by an instructor
    public class Schedule
    {
        public int Id { get; set; }

        //instructor profile that owns this slot
        public int InstructorProfileId { get; set; }
        public InstructorProfile? InstructorProfile { get; set; }

        //Date when the instructor is available
        [Required]
        public DateTime AvailableDate { get; set; }

        //start hour of the slot.
        [Required]
        public string StartTime { get; set; } = string.Empty;

        //end hour of the slot.
        [Required]
        public string EndTime { get; set; } = string.Empty;

        //Default lesson format for this slot
        public string Format { get; set; } = "Online";

        //becomes true when a student books this slot
        public bool IsBooked { get; set; } = false;
    }
}