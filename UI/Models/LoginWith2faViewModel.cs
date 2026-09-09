using System.ComponentModel.DataAnnotations;

namespace UI.Models // Adjust namespace to match your project
{
    public class LoginWith2faViewModel
    {
        [Required]
        [StringLength(7, MinimumLength = 6, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.")]
        [DataType(DataType.Text)]
        [Display(Name = "Authenticator code")]
        public string TwoFactorCode { get; set; }

        public bool RememberMe { get; set; }
        public bool RememberMachine { get; set; }
        public string? ReturnUrl { get; set; }
    }

    public class EnableAuthenticatorViewModel
    {
        [Required]
        [StringLength(7, MinimumLength = 6, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.")]
        [DataType(DataType.Text)]
        [Display(Name = "Verification Code")]
        public string Code { get; set; }

        public string? SharedKey { get; set; }
        public string? AuthenticatorUri { get; set; }
    }
}