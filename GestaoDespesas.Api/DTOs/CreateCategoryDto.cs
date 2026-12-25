using System.ComponentModel.DataAnnotations;

namespace GestaoDespesas.Api.DTOs;

// Data sent by the client when creating (or updating) a category
public class CreateCategoryDto
{
    // [Required] also rejects empty and whitespace-only strings
    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;
}