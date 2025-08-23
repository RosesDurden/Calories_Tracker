namespace Calories_Tracker.Models
{
    public class FoodEntry
    {
        public int Id { get; set; }
        public int FoodId { get; set; }
        public Food Food { get; set; } = new();
        public decimal Quantity { get; set; } // Quantité en grammes
        public DateTime ConsumedAt { get; set; } = DateTime.Now;
        public MealType MealType { get; set; }
        
        // Pour les entrées manuelles
        public bool IsManualEntry { get; set; }
        public string ManualFoodName { get; set; } = string.Empty;
        public decimal ManualCarbohydrates { get; set; }
        public decimal ManualProteins { get; set; }
        public decimal ManualLipids { get; set; }
        
        public decimal CarbohydratesAmount => IsManualEntry ? ManualCarbohydrates : (Food.CarbohydratesPer100g * Quantity) / 100;
        public decimal ProteinsAmount => IsManualEntry ? ManualProteins : (Food.ProteinsPer100g * Quantity) / 100;
        public decimal LipidsAmount => IsManualEntry ? ManualLipids : (Food.LipidsPer100g * Quantity) / 100;
        
        public string DisplayName => IsManualEntry ? ManualFoodName : Food.Name;
    }
}