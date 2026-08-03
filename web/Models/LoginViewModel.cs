using System.ComponentModel.DataAnnotations;

namespace AlRiwaf.Web.Models;

public class LoginViewModel
{
    [Required(ErrorMessage = "Username wajib diisi")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password wajib diisi")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }

    /// <summary>Token Cloudflare Turnstile (cf-turnstile-response).</summary>
    public string? CfTurnstileResponse { get; set; }
}
