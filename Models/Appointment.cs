using System.ComponentModel.DataAnnotations;
namespace StudyBuddy.Models
{
    // Represents a tutoring appointment booked between a student and an instructor
    public class Appointment
    {
        // Serves as the primary key identifier for the appointment
        public int Id { get; set; }

        // Stores the foreign key identifier of the student who books the appointment
        public int StudentId { get; set; }
        // Navigation property that links to the student user entity
        public AppUser? Student { get; set; }

        // Stores the foreign key identifier of the requested course
        public int CourseId { get; set; }
        // Navigation property that links to the associated course entity
        public Course? Course { get; set; }

        // Stores the foreign key identifier of the reserved availability schedule slot
        public int ScheduleId { get; set; }
        // Navigation property that links to the selected schedule entity
        public Schedule? Schedule { get; set; }

        // Stores the optional foreign key identifier for the meeting place type
        public int? MeetingPlaceTypeId { get; set; }
        // Navigation property that links to the meeting place type entity
        public MeetingPlaceType? MeetingPlaceType { get; set; }

        // Stores an optional note submitted by the student during booking
        public string? StudentNote { get; set; }

        // Stores the parent's full name for middle and high school students
        public string? ParentName { get; set; }
        // Stores parent contact details or notes for guardian verification
        [RegularExpression(@"^05\d{2}\s?\d{3}\s?\d{2}\s?\d{2}$", ErrorMessage = "Please enter a valid Turkish phone number (e.g. 05XX XXX XX XX).")]
        public string? ParentContactNote { get; set; }

        // Stores meeting details, location instructions, or online link provided by the instructor
        public string? InstructorMeetingNote { get; set; }

        // Tracks the current approval or completion status of the appointment
        public string Status { get; set; } = "Pending";

        // Records the date and time when the appointment request is created
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        // Navigation property that links to the review submitted after completion
        public Review? Review { get; set; }
    }
}