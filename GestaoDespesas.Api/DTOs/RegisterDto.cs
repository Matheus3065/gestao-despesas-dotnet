using System.ComponentModel.DataAnnotations;

namespace GestaoDespesas.Api.DTOs;

// Data sent by the client when registering a new user
public class RegisterDto
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    // Identity enforces its own password rules too (digit, uppercase, symbol);
    // this only rejects empty or absurdly long values early
    [Required, StringLength(100, MinimumLength = 6)]
    public string Password { get; set; } = string.Empty;
}