namespace Calories_Tracker.Models
{
    public class Food
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal CarbohydratesPer100g { get; set; } // Glucides pour 100g
        public decimal ProteinsPer100g { get; set; } // Protéines pour 100g
        public decimal LipidsPer100g { get; set; } // Lipides pour 100g
        public decimal CaloriesPer100g { get; set; }
        public string Category { get; set; } = string.Empty;
    }
}