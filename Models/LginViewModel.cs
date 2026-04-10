using System.ComponentModel.DataAnnotations;
namespace ALARBA_SITIN_SYSTEM.Models
{
    public class LoginViewModel
    {
        [Required]
        [Display(Name = "ID Number")]
        public string IdNumber { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public string? ReturnUrl { get; set; }
    }
}
