using System.ComponentModel.DataAnnotations;

namespace GestaoDespesas.Api.DTOs;

// Data sent by the client when logging in
public class LoginDto
{
    [Required]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}