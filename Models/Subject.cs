using System.ComponentModel.DataAnnotations;

namespace StudyBuddy.Models
{
    public class Subject
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Branş adı zorunludur.")]
        [StringLength(60)]
        public string Name { get; set; } = string.Empty;

        public ICollection<Course> Courses { get; set; } = new List<Course>();
    }
}