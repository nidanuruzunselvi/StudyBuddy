using System.ComponentModel.DataAnnotations;

namespace StudyBuddy.Models
{
    public class AppUser
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ad Soyad zorunludur.")]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre zorunludur.")]
        public string Password { get; set; } = string.Empty;

        // "Admin", "Instructor", "Student"
        [Required]
        public string Role { get; set; } = "Student";

        // "Pending", "Approved", "Rejected"
        public string ApprovalStatus { get; set; } = "Pending";
        public string? RejectionReason { get; set; }

        // Öğrenciler için: "Ortaokul" veya "Lise"
        public string? GradeLevel { get; set; }
        public string? City { get; set; }
        public string? District { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public InstructorProfile? InstructorProfile { get; set; }
    }
}