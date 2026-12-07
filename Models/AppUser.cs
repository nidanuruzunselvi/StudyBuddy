using System.ComponentModel.DataAnnotations;

namespace StudyBuddy.Models
{
    // Represents an application user such as an admin, instructor, or student
    public class AppUser
    {
        // Serves as the primary key identifier for the user
        public int Id { get; set; }

        // Stores the user's full name with a maximum length of 100 characters
        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        // Stores the user's email address used for login and communication
        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        public string Email { get; set; } = string.Empty;

        // Stores the user's account password
        [Required(ErrorMessage = "Password is required.")]
        public string Password { get; set; } = string.Empty;

        // Defines the user's system role ("Admin", "Instructor", or "Student")
        [Required]
        public string Role { get; set; } = "Student";

        // Tracks the account approval status ("Pending", "Approved", or "Rejected")
        public string ApprovalStatus { get; set; } = "Pending";

        // Stores the reason provided when an instructor application is rejected
        public string? RejectionReason { get; set; }

        // Specifies the grade level for students ("Middle School" or "High School")
        public string? GradeLevel { get; set; }

        // Stores the user's city of residence
        public string? City { get; set; }

        // Stores the user's district of residence
        public string? District { get; set; }

        // Records the date and time when the user account is created
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation property that links to the extended profile details for an instructor
        public InstructorProfile? InstructorProfile { get; set; }
    }
}