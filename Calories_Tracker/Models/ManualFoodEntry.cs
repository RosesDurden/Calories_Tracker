namespace Calories_Tracker.Models
{
    public class ManualFoodEntry
    {
        public string FoodName { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public decimal Carbohydrates { get; set; }
        public decimal Proteins { get; set; }
        public decimal Lipids { get; set; }
        public MealType MealType { get; set; }
    }
}