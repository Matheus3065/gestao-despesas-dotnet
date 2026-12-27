using System.Globalization;
using System.Security.Claims;
using GestaoDespesas.Api.Controllers;
using GestaoDespesas.Api.DTOs;
using GestaoDespesas.Api.Models;
using GestaoDespesas.Tests.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace GestaoDespesas.Tests;

public class DashboardControllerTests
{
    private const string UserId = "user-1";
    private const string OtherUserId = "user-2";

    private static DateTime D(string iso) => DateTime.Parse(iso, CultureInfo.InvariantCulture);

    // Builds the controller with a fake authenticated user (the "sub" claim is the user id)
    private static DashboardController CreateController(TestDb db, string userId = UserId)
    {
        var identity = new ClaimsIdentity(new[] { new Claim("sub", userId) }, "TestAuth");

        return new DashboardController(db.Context)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            }
        };
    }

    // Calls the endpoint and unwraps the 200 OK body
    private static async Task<DashboardSummaryDto> GetSummaryAsync(TestDb db, int year = 2026, int month = 12)
    {
        var result = await CreateController(db).GetSummary(year, month);
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        return Assert.IsType<DashboardSummaryDto>(ok.Value);
    }

    private static Category AddCategory(TestDb db, string name, string userId = UserId)
    {
        var category = new Category { Name = name, UserId = userId };
        db.Context.Categories.Add(category);
        db.Context.SaveChanges();
        return category;
    }

    private static void AddExpense(TestDb db, Category category, decimal amount, string date, string userId = UserId)
    {
        db.Context.Expenses.Add(new Expense
        {
            Description = "Test",
            Amount = amount,
            Date = D(date),
            CategoryId = category.Id,
            UserId = userId
        });
        db.Context.SaveChanges();
    }

    private static void AddIncome(TestDb db, decimal amount, string date, string userId = UserId)
    {
        db.Context.Incomes.Add(new Income { Description = "Test", Amount = amount, Date = D(date), UserId = userId });
        db.Context.SaveChanges();
    }

    private static void AddBudget(TestDb db, decimal amount, string userId = UserId)
    {
        db.Context.MonthlyBudgets.Add(new MonthlyBudget { UserId = userId, Year = 2026, Month = 12, Amount = amount });
        db.Context.SaveChanges();
    }

    // A small, easy-to-calculate month: income 2500, expenses 200 (Food 150, Transport 50)
    private static void SeedTypicalMonth(TestDb db)
    {
        var food = AddCategory(db, "Food");
        var transport = AddCategory(db, "Transport");

        AddIncome(db, 2000m, "2026-12-01");
        AddIncome(db, 500m, "2026-12-15");

        AddExpense(db, food, 100m, "2026-12-05");
        AddExpense(db, food, 50m, "2026-12-20");
        AddExpense(db, transport, 50m, "2026-12-10");
    }

    [Fact]
    public async Task Calculates_Totals_And_Balance()
    {
        // Arrange
        using var db = new TestDb();
        SeedTypicalMonth(db);

        // Act
        var summary = await GetSummaryAsync(db);

        // Assert
        Assert.Equal(2026, summary.Year);
        Assert.Equal(12, summary.Month);
        Assert.Equal(2500m, summary.TotalIncome);
        Assert.Equal(200m, summary.TotalExpenses);
        Assert.Equal(2300m, summary.Balance);
    }

    [Fact]
    public async Task Groups_By_Category_Sorted_By_Total_With_Percentages()
    {
        // Arrange
        using var db = new TestDb();
        SeedTypicalMonth(db);

        // Act
        var summary = await GetSummaryAsync(db);

        // Assert: biggest category first, percentages are relative to total expenses
        Assert.Equal(2, summary.ExpensesByCategory.Count);

        Assert.Equal("Food", summary.ExpensesByCategory[0].CategoryName);
        Assert.Equal(150m, summary.ExpensesByCategory[0].Total);
        Assert.Equal(75m, summary.ExpensesByCategory[0].Percentage);

        Assert.Equal("Transport", summary.ExpensesByCategory[1].CategoryName);
        Assert.Equal(50m, summary.ExpensesByCategory[1].Total);
        Assert.Equal(25m, summary.ExpensesByCategory[1].Percentage);
    }

    [Fact]
    public async Task Only_Counts_Data_Of_The_Requested_Month_And_User()
    {
        // Arrange
        using var db = new TestDb();
        var food = AddCategory(db, "Food");

        // Inside December: first and last day are both included
        AddExpense(db, food, 100m, "2026-12-01");
        AddExpense(db, food, 40m, "2026-12-31");
        AddIncome(db, 1000m, "2026-12-10");

        // Outside December: previous month and the first day of the next month
        AddExpense(db, food, 999m, "2026-11-30");
        AddExpense(db, food, 999m, "2027-01-01");
        AddIncome(db, 999m, "2026-11-30");

        // Another user's data in the same month
        var otherCategory = AddCategory(db, "Food", OtherUserId);
        AddExpense(db, otherCategory, 999m, "2026-12-15", OtherUserId);
        AddIncome(db, 999m, "2026-12-15", OtherUserId);

        // Act
        var summary = await GetSummaryAsync(db);

        // Assert: only the 140 of expenses and the 1000 of income count
        Assert.Equal(140m, summary.TotalExpenses);
        Assert.Equal(1000m, summary.TotalIncome);
        Assert.Equal(860m, summary.Balance);
        Assert.Single(summary.ExpensesByCategory);
    }

    [Fact]
    public async Task Empty_Month_Returns_Zeros_And_No_Budget()
    {
        // Arrange: no data at all
        using var db = new TestDb();

        // Act
        var summary = await GetSummaryAsync(db);

        // Assert: zeros instead of errors, and "no budget" is null (not zero)
        Assert.Equal(0m, summary.TotalIncome);
        Assert.Equal(0m, summary.TotalExpenses);
        Assert.Equal(0m, summary.Balance);
        Assert.Empty(summary.ExpensesByCategory);
        Assert.Null(summary.Budget);
        Assert.Null(summary.BudgetRemaining);
        Assert.Null(summary.BudgetUsedPercentage);
    }

    [Theory]
    [InlineData(400.0, 100.0, 300.0, 25.0)]   // under budget
    [InlineData(100.0, 150.0, -50.0, 150.0)]  // over budget: remaining is negative
    [InlineData(300.0, 100.0, 200.0, 33.3)]   // percentage is rounded to 1 decimal
    [InlineData(500.0, 0.0, 500.0, 0.0)]      // budget set, nothing spent yet
    public async Task Budget_Remaining_And_Used_Percentage_Are_Calculated(
        double budget, double spent, double expectedRemaining, double expectedUsed)
    {
        // Arrange
        using var db = new TestDb();
        AddBudget(db, (decimal)budget);

        if (spent > 0)
        {
            AddExpense(db, AddCategory(db, "Food"), (decimal)spent, "2026-12-10");
        }

        // Act
        var summary = await GetSummaryAsync(db);

        // Assert
        Assert.Equal((decimal)budget, summary.Budget);
        Assert.Equal((decimal)expectedRemaining, summary.BudgetRemaining);
        Assert.Equal((decimal)expectedUsed, summary.BudgetUsedPercentage);
    }

    [Fact]
    public async Task Budget_Of_Another_User_Is_Ignored()
    {
        // Arrange: only user-2 has a budget for the month
        using var db = new TestDb();
        AddBudget(db, 400m, OtherUserId);

        // Act: user-1 asks for the summary
        var summary = await GetSummaryAsync(db);

        // Assert
        Assert.Null(summary.Budget);
    }

    [Theory]
    [InlineData(2026, 0)]    // month too low
    [InlineData(2026, 13)]   // month too high
    [InlineData(1999, 12)]   // year too low
    [InlineData(2101, 1)]    // year too high
    public async Task Invalid_Period_Returns_Bad_Request(int year, int month)
    {
        // Arrange
        using var db = new TestDb();

        // Act
        var result = await CreateController(db).GetSummary(year, month);

        // Assert
        Assert.IsType<BadRequestObjectResult>(result.Result);
    }
}