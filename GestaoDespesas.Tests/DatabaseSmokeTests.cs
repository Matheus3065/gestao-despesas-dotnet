using GestaoDespesas.Api.Models;
using GestaoDespesas.Tests.Helpers;
using Microsoft.EntityFrameworkCore;

namespace GestaoDespesas.Tests;

public class DatabaseSmokeTests
{
    [Fact]
    public void Can_Save_And_Read_A_Category()
    {
        // Arrange: a fresh database and one category
        using var db = new TestDb();
        db.Context.Categories.Add(new Category { Name = "Food", UserId = "user-1" });

        // Act: save, then read it back without using the tracked instance
        db.Context.SaveChanges();
        var saved = db.Context.Categories.AsNoTracking().Single();

        // Assert
        Assert.Equal("Food", saved.Name);
        Assert.Equal("user-1", saved.UserId);
    }

    [Fact]
    public void Budget_For_Same_User_And_Month_Must_Be_Unique()
    {
        // Arrange: two budgets for the same user, year and month
        using var db = new TestDb();
        db.Context.MonthlyBudgets.Add(new MonthlyBudget { UserId = "user-1", Year = 2026, Month = 12, Amount = 500m });
        db.Context.MonthlyBudgets.Add(new MonthlyBudget { UserId = "user-1", Year = 2026, Month = 12, Amount = 800m });

        // Act + Assert: the unique index must reject the duplicate
        Assert.Throws<DbUpdateException>(() => db.Context.SaveChanges());
    }
}