using AdminModels;
using System.ComponentModel.DataAnnotations;

namespace UserForms
{
    public class UserLoginForm
    {
        [Required]
        [EmailAddress]
        [MaxLength(40)]
        public string email { get; set; } = "";

        [Required]
        [MaxLength(128)]
        public string password { get; set; } = "";
    }

    public class UserTokenForm
    {
        [Required]
        [MaxLength(15)]
        public string id { get; set; } = "";
    }

    public class UserPostForm
    {
        [Required]
        [MaxLength(30)]
        public string nome { get; set; } = "";

        [Required]
        [MaxLength(15)]
        public string username { get; set; } = "";

        [Required]
        [EmailAddress]
        [MaxLength(40)]
        public string email { get; set; } = "";

        [Required]
        [MinLength(12)]
        [MaxLength(128)]
        public string password { get; set; } = "";
    }

    public class UserRuoloUpdateForm
    {
        public RuoloUtente ruolo { get; set; } = RuoloUtente.User;
    }

    public class ChangePasswordForm
    {
        [Required]
        [MinLength(12)]
        [MaxLength(20)]
        public string oldPassword { get; set; } = "";

        [Required]
        [MinLength(12)]
        [MaxLength(20)]
        public string newPassword { get; set; } = "";
    }
}
