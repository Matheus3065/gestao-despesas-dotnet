using GestaoDespesas.Api.Models;

namespace GestaoDespesas.Api.DTOs;

// Data sent by the client when creating (or updating) a recurring expense rule.
// LastGeneratedDate is intentionally absent: it is managed only by the server.
public class CreateRecurringExpenseDto
{
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public int CategoryId { get; set; }
    public RecurrenceFrequency Frequency { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IsActive { get; set; } = true;
}