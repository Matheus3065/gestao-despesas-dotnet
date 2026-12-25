using System.ComponentModel.DataAnnotations;

namespace GestaoDespesas.Api.DTOs;

// Data sent by the client when creating (or updating) an expense
public class CreateExpenseDto
{
    [Required, StringLength(200)]
    public string Description { get; set; } = string.Empty;

    // ParseLimitsInInvariantCulture makes "0.01" mean the same on every machine,
    // regardless of regional settings (e.g. Portuguese uses a decimal comma)
    [Range(typeof(decimal), "0.01", "1000000000", ParseLimitsInInvariantCulture = true)]
    public decimal Amount { get; set; }

    // Rejects a missing date (which would default to year 0001) and absurd dates
    [Range(typeof(DateTime), "2000-01-01", "2100-01-01", ParseLimitsInInvariantCulture = true)]
    public DateTime Date { get; set; }

    [Range(1, int.MaxValue)]
    public int CategoryId { get; set; }
}