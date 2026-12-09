namespace GestaoDespesas.Api.DTOs;

// Monthly overview returned by the dashboard endpoint
public class DashboardSummaryDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal TotalIncome { get; set; }
    public decimal TotalExpenses { get; set; }

    // Income minus expenses (negative when the user spent more than they earned)
    public decimal Balance { get; set; }

    // Expenses grouped by category, largest first
    public List<CategoryTotalDto> ExpensesByCategory { get; set; } = new();
}