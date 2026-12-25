using System.ComponentModel.DataAnnotations;
using GestaoDespesas.Api.Models;

namespace GestaoDespesas.Api.DTOs;

// Data sent by the client when creating (or updating) a recurring expense rule.
// LastGeneratedDate is intentionally absent: it is managed only by the server.
public class CreateRecurringExpenseDto
{
    [Required, StringLength(200)]
    public string Description { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.01", "1000000000", ParseLimitsInInvariantCulture = true)]
    public decimal Amount { get; set; }

    [Range(1, int.MaxValue)]
    public int CategoryId { get; set; }

    // Rejects numbers that are not a defined frequency (e.g. 99)
    [EnumDataType(typeof(RecurrenceFrequency))]
    public RecurrenceFrequency Frequency { get; set; }

    [Range(typeof(DateTime), "2000-01-01", "2100-01-01", ParseLimitsInInvariantCulture = true)]
    public DateTime StartDate { get; set; }

    // Optional: a null end date passes validation (the rule never ends)
    [Range(typeof(DateTime), "2000-01-01", "2100-01-01", ParseLimitsInInvariantCulture = true)]
    public DateTime? EndDate { get; set; }

    public bool IsActive { get; set; } = true;
}