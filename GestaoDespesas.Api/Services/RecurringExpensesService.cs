using Microsoft.EntityFrameworkCore;
using GestaoDespesas.Api.Data;
using GestaoDespesas.Api.Models;

namespace GestaoDespesas.Api.Services;

// Generates real Expense rows from recurring expense rules.
// Kept separate from the controller so it can be reused (e.g. by a
// background job later) and unit tested on its own.
public class RecurringExpenseService
{
    private readonly ApplicationDbContext _context;

    public RecurringExpenseService(ApplicationDbContext context)
    {
        _context = context;
    }

    // Creates every missing expense, up to and including the given date,
    // for all active rules of the user. Returns how many were created.
    public async Task<int> GenerateDueExpensesAsync(string userId, DateTime upTo)
    {
        var rules = await _context.RecurringExpenses
            .Where(r => r.UserId == userId && r.IsActive)
            .ToListAsync();

        var created = 0;

        foreach (var rule in rules)
        {
            // Occurrence n is always computed from the start date, instead of
            // from the previous occurrence. This avoids "date drift": a rule
            // starting on Jan 31 would otherwise become the 28th after February.
            for (var n = 0; ; n++)
            {
                var occurrence = GetOccurrenceDate(rule.StartDate.Date, rule.Frequency, n);

                // Stop when we pass today or the end of the rule
                if (occurrence > upTo.Date) break;
                if (rule.EndDate.HasValue && occurrence > rule.EndDate.Value.Date) break;

                // Skip occurrences that were already generated in a previous run.
                // This is what makes the operation safe to call repeatedly.
                if (rule.LastGeneratedDate.HasValue && occurrence <= rule.LastGeneratedDate.Value.Date)
                {
                    continue;
                }

                _context.Expenses.Add(new Expense
                {
                    Description = rule.Description,
                    Amount = rule.Amount,
                    Date = occurrence,
                    CategoryId = rule.CategoryId,
                    UserId = rule.UserId
                });

                rule.LastGeneratedDate = occurrence;
                created++;
            }
        }

        // One SaveChanges: new expenses and updated rules are saved together
        // in a single transaction (all or nothing)
        await _context.SaveChangesAsync();

        return created;
    }

    // Returns the date of the n-th occurrence (n = 0 is the start date itself)
    private static DateTime GetOccurrenceDate(DateTime start, RecurrenceFrequency frequency, int n)
    {
        return frequency switch
        {
            RecurrenceFrequency.Weekly => start.AddDays(7 * n),
            RecurrenceFrequency.Monthly => start.AddMonths(n),
            RecurrenceFrequency.Yearly => start.AddYears(n),
            _ => throw new ArgumentOutOfRangeException(nameof(frequency))
        };
    }
}