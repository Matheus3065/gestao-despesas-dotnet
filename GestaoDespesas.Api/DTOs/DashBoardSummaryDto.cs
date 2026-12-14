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

    // Budget fields are null when the user has not set a budget for the month
public decimal? Budget { get; set; }

// Budget minus expenses (negative when the user went over budget)
public decimal? BudgetRemaining { get; set; }

// Share of the budget already spent, from 0 upwards (above 100 means over budget)
public decimal? BudgetUsedPercentage { get; set; }
}