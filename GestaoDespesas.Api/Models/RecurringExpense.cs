namespace GestaoDespesas.Api.Models;

// A rule describing an expense that repeats over time (e.g. rent, subscriptions).
// The rule itself is not an expense: actual Expense rows are generated from it.
public class RecurringExpense
{
    public int Id { get; set; }

    // Description copied to each generated expense (e.g. "Netflix")
    public string Description { get; set; } = string.Empty;

    // Amount copied to each generated expense
    public decimal Amount { get; set; }

    // Category assigned to each generated expense
    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    // How often the expense repeats
    public RecurrenceFrequency Frequency { get; set; }

    // Date of the first occurrence
    public DateTime StartDate { get; set; }

    // Optional last date on which the rule can generate expenses.
    // Null means the rule never ends.
    public DateTime? EndDate { get; set; }

    // Date of the most recent occurrence already generated.
    // Null means nothing has been generated yet. Used to avoid creating duplicates.
    public DateTime? LastGeneratedDate { get; set; }

    // Allows pausing a rule without deleting it
    public bool IsActive { get; set; } = true;

    // Owner of the rule
    public string UserId { get; set; } = string.Empty;
}