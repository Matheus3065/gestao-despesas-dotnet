using System.Globalization;
using GestaoDespesas.Api.Models;
using GestaoDespesas.Api.Services;
using GestaoDespesas.Tests.Helpers;
using Microsoft.EntityFrameworkCore;

namespace GestaoDespesas.Tests;

public class RecurringExpenseServiceTests
{
    private const string UserId = "user-1";

    // Parses "yyyy-MM-dd" in a culture-independent way (attributes cannot hold DateTime values)
    private static DateTime D(string iso) => DateTime.Parse(iso, CultureInfo.InvariantCulture);

    // Creates a category (required by the foreign key) and a recurring rule that uses it
    private static RecurringExpense CreateRule(
        TestDb db,
        RecurrenceFrequency frequency,
        DateTime start,
        DateTime? end = null,
        bool isActive = true,
        string userId = UserId)
    {
        var category = new Category { Name = "Subscriptions", UserId = userId };
        db.Context.Categories.Add(category);
        db.Context.SaveChanges();

        var rule = new RecurringExpense
        {
            Description = "Netflix",
            Amount = 15.99m,
            CategoryId = category.Id,
            Frequency = frequency,
            StartDate = start,
            EndDate = end,
            IsActive = isActive,
            UserId = userId
        };
        db.Context.RecurringExpenses.Add(rule);
        db.Context.SaveChanges();

        return rule;
    }

    // Reads all generated expense dates back from the database, sorted
    private static List<DateTime> GeneratedDates(TestDb db) =>
        db.Context.Expenses.AsNoTracking().Select(e => e.Date).ToList().OrderBy(d => d).ToList();

    // One test method, several scenarios: xUnit runs it once per InlineData line
    [Theory]
    [InlineData(RecurrenceFrequency.Weekly, "2026-01-01", "2026-01-29", 5)]
    [InlineData(RecurrenceFrequency.Monthly, "2026-01-15", "2026-04-20", 4)]
    [InlineData(RecurrenceFrequency.Yearly, "2024-03-10", "2026-12-31", 3)]
    public async Task Generates_The_Expected_Number_Of_Expenses_For_Each_Frequency(
        RecurrenceFrequency frequency, string start, string upTo, int expected)
    {
        // Arrange
        using var db = new TestDb();
        CreateRule(db, frequency, D(start));
        var service = new RecurringExpenseService(db.Context);

        // Act
        var created = await service.GenerateDueExpensesAsync(UserId, D(upTo));

        // Assert: the returned count and the rows in the database agree
        Assert.Equal(expected, created);
        Assert.Equal(expected, db.Context.Expenses.Count());
    }

    [Fact]
    public async Task Calling_Twice_Does_Not_Create_Duplicates()
    {
        // Arrange
        using var db = new TestDb();
        CreateRule(db, RecurrenceFrequency.Monthly, D("2026-01-15"));
        var service = new RecurringExpenseService(db.Context);

        // Act
        var first = await service.GenerateDueExpensesAsync(UserId, D("2026-04-20"));
        var second = await service.GenerateDueExpensesAsync(UserId, D("2026-04-20"));

        // Assert: the second run finds nothing new to create
        Assert.Equal(4, first);
        Assert.Equal(0, second);
        Assert.Equal(4, db.Context.Expenses.Count());
    }

    [Fact]
    public async Task Later_Runs_Only_Create_The_Missing_Expenses()
    {
        // Arrange
        using var db = new TestDb();
        CreateRule(db, RecurrenceFrequency.Monthly, D("2026-01-15"));
        var service = new RecurringExpenseService(db.Context);

        // Act: first run covers Jan and Feb, second run covers Mar and Apr
        var first = await service.GenerateDueExpensesAsync(UserId, D("2026-02-28"));
        var second = await service.GenerateDueExpensesAsync(UserId, D("2026-04-30"));

        // Assert
        Assert.Equal(2, first);
        Assert.Equal(2, second);
        Assert.Equal(
            new[] { D("2026-01-15"), D("2026-02-15"), D("2026-03-15"), D("2026-04-15") },
            GeneratedDates(db));
    }

    [Fact]
    public async Task Inactive_Rule_Generates_Nothing()
    {
        // Arrange
        using var db = new TestDb();
        CreateRule(db, RecurrenceFrequency.Monthly, D("2026-01-01"), isActive: false);
        var service = new RecurringExpenseService(db.Context);

        // Act
        var created = await service.GenerateDueExpensesAsync(UserId, D("2026-12-31"));

        // Assert
        Assert.Equal(0, created);
        Assert.Empty(db.Context.Expenses);
    }

    [Fact]
    public async Task Rule_Stops_At_Its_End_Date()
    {
        // Arrange: ends on Mar 15, so the Apr 1 occurrence must not exist
        using var db = new TestDb();
        CreateRule(db, RecurrenceFrequency.Monthly, D("2026-01-01"), end: D("2026-03-15"));
        var service = new RecurringExpenseService(db.Context);

        // Act: we ask for the whole year, but the rule ends earlier
        var created = await service.GenerateDueExpensesAsync(UserId, D("2026-12-31"));

        // Assert
        Assert.Equal(3, created);
        Assert.Equal(
            new[] { D("2026-01-01"), D("2026-02-01"), D("2026-03-01") },
            GeneratedDates(db));
    }

    [Fact]
    public async Task Rule_Starting_In_The_Future_Generates_Nothing()
    {
        // Arrange
        using var db = new TestDb();
        CreateRule(db, RecurrenceFrequency.Monthly, D("2027-01-01"));
        var service = new RecurringExpenseService(db.Context);

        // Act
        var created = await service.GenerateDueExpensesAsync(UserId, D("2026-12-31"));

        // Assert
        Assert.Equal(0, created);
    }

    [Fact]
    public async Task Monthly_Rule_On_Day_31_Does_Not_Drift()
    {
        // Arrange: a rule that starts on Jan 31
        using var db = new TestDb();
        CreateRule(db, RecurrenceFrequency.Monthly, D("2026-01-31"));
        var service = new RecurringExpenseService(db.Context);

        // Act
        await service.GenerateDueExpensesAsync(UserId, D("2026-05-31"));

        // Assert: February is clamped to the 28th, but March goes back to the 31st.
        // If each date were computed from the previous one, March would stay on the 28th.
        Assert.Equal(
            new[] { D("2026-01-31"), D("2026-02-28"), D("2026-03-31"), D("2026-04-30"), D("2026-05-31") },
            GeneratedDates(db));
    }

    [Fact]
    public async Task Rules_Of_Other_Users_Are_Not_Touched()
    {
        // Arrange: the only rule belongs to user-2
        using var db = new TestDb();
        var otherUsersRule = CreateRule(db, RecurrenceFrequency.Monthly, D("2026-01-01"), userId: "user-2");
        var service = new RecurringExpenseService(db.Context);

        // Act: user-1 asks for generation
        var created = await service.GenerateDueExpensesAsync(UserId, D("2026-12-31"));

        // Assert: nothing was created, and the other user's rule was left alone
        Assert.Equal(0, created);
        Assert.Empty(db.Context.Expenses);
        Assert.Null(db.Context.RecurringExpenses.AsNoTracking().Single(r => r.Id == otherUsersRule.Id).LastGeneratedDate);
    }
}