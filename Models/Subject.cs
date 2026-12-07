using System.ComponentModel.DataAnnotations;

namespace StudyBuddy.Models
{
    //represents a lesson subject or category like math or physics
    public class Subject
    {
        public int Id { get; set; }

        //subject name required for courses
        [Required(ErrorMessage = "Subject name is required.")]
        [StringLength(60)]
        public string Name { get; set; } = string.Empty;

        //courses linked to this subject
        public ICollection<Course> Courses { get; set; } = new List<Course>();
    }
}