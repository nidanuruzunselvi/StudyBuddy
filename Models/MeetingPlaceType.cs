using System.ComponentModel.DataAnnotations;

namespace StudyBuddy.Models
{
    public class MeetingPlaceType
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Mekan tipi zorunludur.")]
        [StringLength(60)]
        public string Name { get; set; } = string.Empty;
    }
}