using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AceBookApp.Models
{
    [Index(nameof(Email), IsUnique = true)]
    public class Account
    {
        [Key]
        public string UserId { get; set; }

        [Required]
        public string FirstName { get; set; }

        [Required]
        public string Surname { get; set; }

        [Required]
        [RegularExpression(@"^[a-zA-Z0-9+_.-]+@[a-zA-Z0-9.-]+$")]
        public string Email { get; set; }

        [Required]
        [DataType(DataType.Password)]
        [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d)(?=.*[^A-Za-z\d])[A-Za-z\d\S]{6,}$",
        ErrorMessage = "Password must be at least 6 characters long and include at least one letter, one number, and one special character.")]
        public string Password { get; set; }

        [Required]
        public string DOBDate { get; set; }

        [Required]
        public string DOBMon { get; set; }

        [Required]
        public string DOBYear { get; set; }

        [Required]
        public string Gender { get; set; }

        [NotMapped]
        public List<SelectListItem>? DateList { get; set; }

        [NotMapped]
        public List<SelectListItem>? MonthList { get; set; }

        [NotMapped]
        public List<SelectListItem>? YearList { get; set; }

        [DataType(DataType.ImageUrl)]
        public string? ProfileImagePath { get; set; }

        [DataType(DataType.ImageUrl)]
        public string? CoverImagePath { get; set; }

        public string? Status { get; set; }
    }
}
