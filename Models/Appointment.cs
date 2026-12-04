namespace StudyBuddy.Models
{
    public class Appointment
    {
        public int Id { get; set; }

        public int StudentId { get; set; }
        public AppUser? Student { get; set; }

        public int CourseId { get; set; }
        public Course? Course { get; set; }

        public int ScheduleId { get; set; }
        public Schedule? Schedule { get; set; }

        public int? MeetingPlaceTypeId { get; set; }
        public MeetingPlaceType? MeetingPlaceType { get; set; }

        public string? StudentNote { get; set; }

        public string? ParentName { get; set; }
        public string? ParentContactNote { get; set; }

        public string? InstructorMeetingNote { get; set; }

        public string Status { get; set; } = "Pending";

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public Review? Review { get; set; }
    }
}