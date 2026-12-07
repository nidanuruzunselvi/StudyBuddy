using System.ComponentModel.DataAnnotations;

namespace StudyBuddy.Models
{
    // Represents a tutoring course listing offered by an instructor
    public class Course
    {
        // Serves as the primary key identifier for the course
        public int Id { get; set; }

        // Stores the foreign key identifier of the instructor profile
        public int InstructorProfileId { get; set; }
        // Navigation property that links to the associated instructor profile entity
        public InstructorProfile? InstructorProfile { get; set; }

        // Stores the foreign key identifier of the academic subject
        public int SubjectId { get; set; }
        // Navigation property that links to the associated subject entity
        public Subject? Subject { get; set; }

        // Stores the title of the course with a maximum length of 120 characters
        [Required(ErrorMessage = "Course title is required.")]
        [StringLength(120)]
        public string Title { get; set; } = string.Empty;

        // Stores a detailed description of the course content
        [Required(ErrorMessage = "Course description is required.")]
        public string Description { get; set; } = string.Empty;

        // Specifies the target education level for the course (e.g., "Middle School" or "High School")
        [Required]
        public string EducationLevel { get; set; } = "High School";

        // Specifies the delivery format of the course (e.g., "Online", "In-Person", or "Both")
        [Required]
        public string DeliveryFormat { get; set; } = "Online";

        // Stores the hourly tutoring fee within the allowed range of 50 TL to 5000 TL
        [Range(50, 5000, ErrorMessage = "Hourly rate must be between 50 TL and 5000 TL.")]
        public decimal HourlyRate { get; set; }

        // Indicates whether the course listing is currently active and visible to students
        public bool IsActive { get; set; } = true;

        // Navigation property that holds the collection of appointments booked for this course
        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}