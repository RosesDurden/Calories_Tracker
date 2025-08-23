namespace Calories_Tracker.Models
{
    public class MacronutrientSummary
    {
        public decimal TotalCarbohydrates { get; set; }
        public decimal TotalProteins { get; set; }
        public decimal TotalLipids { get; set; }
        
        // Seuils quotidiens
        public const decimal CarbohydratesLimit = 230m;
        public const decimal ProteinsLimit = 128m;
        public const decimal LipidsLimit = 68m;
        
        // Pourcentages
        public decimal CarbohydratesPercentage => Math.Min((TotalCarbohydrates / CarbohydratesLimit) * 100, 100);
        public decimal ProteinsPercentage => Math.Min((TotalProteins / ProteinsLimit) * 100, 100);
        public decimal LipidsPercentage => Math.Min((TotalLipids / LipidsLimit) * 100, 100);
        
        // Status de couleur
        public string CarbohydratesStatus => TotalCarbohydrates > CarbohydratesLimit ? "danger" : "success";
        public string ProteinsStatus => TotalProteins > ProteinsLimit ? "danger" : "success";
        public string LipidsStatus => TotalLipids > LipidsLimit ? "danger" : "success";
    }
}