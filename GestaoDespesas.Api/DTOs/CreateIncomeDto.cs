using System.ComponentModel.DataAnnotations;

namespace GestaoDespesas.Api.DTOs;

// Data sent by the client when creating (or updating) an income entry
public class CreateIncomeDto
{
    [Required, StringLength(200)]
    public string Description { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.01", "1000000000", ParseLimitsInInvariantCulture = true)]
    public decimal Amount { get; set; }

    [Range(typeof(DateTime), "2000-01-01", "2100-01-01", ParseLimitsInInvariantCulture = true)]
    public DateTime Date { get; set; }
}