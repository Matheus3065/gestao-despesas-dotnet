namespace GestaoDespesas.Api.DTOs;

// Application-wide numbers shown to administrators (aggregates only,
// never an individual user's financial data)
public class AdminStatsDto
{
    public int TotalUsers { get; set; }
    public int BlockedUsers { get; set; }
    public int TotalCategories { get; set; }
    public int TotalExpenses { get; set; }
    public int TotalIncomes { get; set; }
    public int ActiveRecurringRules { get; set; }

    // Users with at least one expense or income dated in the current month
    public int UsersWithActivityThisMonth { get; set; }

    // Sum of all users' expenses dated in the current month
    public decimal ExpensesAmountThisMonth { get; set; }
}