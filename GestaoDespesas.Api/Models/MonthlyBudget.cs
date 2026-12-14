namespace GestaoDespesas.Api.Models;

//the spending limit a user defines for a given month.
//there can be at most one budget per user per month (enforced by a unique index).

    public class MonthlyBudget
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public int Year { get; set; }
       //Month number, from 1 to 12
        public int Month { get; set; }
        //Maximun amount the user plans to spend in this month.
        public decimal Amount { get; set; }

    }

