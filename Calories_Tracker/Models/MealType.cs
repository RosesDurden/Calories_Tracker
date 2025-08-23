namespace Calories_Tracker.Models
{
    public enum MealType
    {
        PetitDejeuner = 1,
        CollationMatin = 2,
        Dejeuner = 3,
        CollationApresMidi = 4,
        CollationApresSport = 5,
        Diner = 6,
        CollationSoir = 7
    }

    public static class MealTypeExtensions
    {
        public static string GetDisplayName(this MealType mealType)
        {
            return mealType switch
            {
                MealType.PetitDejeuner => "Petit déjeuner",
                MealType.CollationMatin => "Collation matin",
                MealType.Dejeuner => "Déjeuner",
                MealType.CollationApresMidi => "Collation après-midi",
                MealType.CollationApresSport => "Collation après sport",
                MealType.Diner => "Dîner",
                MealType.CollationSoir => "Collation soir",
                _ => mealType.ToString()
            };
        }
    }
}