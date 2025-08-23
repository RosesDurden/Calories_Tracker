using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Calories_Tracker.Models;
using Calories_Tracker.Services;

namespace Calories_Tracker.Pages
{
    public class IndexModel : PageModel
    {
        private readonly ILogger<IndexModel> _logger;
        private readonly IFoodDatabaseService _foodDatabaseService;

        public IndexModel(ILogger<IndexModel> logger, IFoodDatabaseService foodDatabaseService)
        {
            _logger = logger;
            _foodDatabaseService = foodDatabaseService;
        }

        public List<FoodEntry> TodayEntries { get; set; } = new();
        public MacronutrientSummary MacroSummary { get; set; } = new();
        
        [BindProperty]
        public ManualFoodEntry NewManualEntry { get; set; } = new();
        
        [BindProperty]
        public string BarcodeValue { get; set; } = string.Empty;
        
        [BindProperty]
        public decimal BarcodeQuantity { get; set; }
        
        [BindProperty]
        public MealType SelectedMealType { get; set; }

        [BindProperty]
        public string SearchTerm { get; set; } = string.Empty;

        public List<Food> SearchResults { get; set; } = new();
        public string? ErrorMessage { get; set; }
        public string? SuccessMessage { get; set; }
        public Food? ScannedProduct { get; set; } // Produit trouvé par code-barres

        public void OnGet()
        {
            LoadData();
        }

        public IActionResult OnPostAddManualEntry()
        {
            if (ModelState.IsValid && !string.IsNullOrEmpty(NewManualEntry.FoodName))
            {
                var entry = new FoodEntry
                {
                    IsManualEntry = true,
                    ManualFoodName = NewManualEntry.FoodName,
                    Quantity = NewManualEntry.Quantity,
                    ManualCarbohydrates = NewManualEntry.Carbohydrates,
                    ManualProteins = NewManualEntry.Proteins,
                    ManualLipids = NewManualEntry.Lipids,
                    MealType = NewManualEntry.MealType,
                    ConsumedAt = DateTime.Now
                };

                AddEntryToSession(entry);
                SuccessMessage = $"Aliment '{NewManualEntry.FoodName}' ajout� avec succ�s !";
                
                // Reset du formulaire
                NewManualEntry = new ManualFoodEntry();
            }
            else
            {
                ErrorMessage = "Veuillez remplir tous les champs obligatoires.";
            }

            LoadData();
            return Page();
        }

        public async Task<IActionResult> OnPostSearchBarcodeAsync()
        {
            if (!string.IsNullOrEmpty(BarcodeValue))
            {
                var food = await GetFoodByBarcode(BarcodeValue);
                if (food != null)
                {
                    ScannedProduct = food;
                    SuccessMessage = $"Produit trouvé : {food.Name} ({food.Category})";
                }
                else
                {
                    ErrorMessage = "Aucun aliment trouvé pour ce code-barres. Essayez la saisie manuelle.";
                    ScannedProduct = null;
                }
            }
            else
            {
                ErrorMessage = "Veuillez saisir un code-barres valide.";
            }

            LoadData();
            return Page();
        }

        public async Task<IActionResult> OnPostAddBarcodeEntryAsync()
        {
            if (!string.IsNullOrEmpty(BarcodeValue) && BarcodeQuantity > 0)
            {
                var food = await GetFoodByBarcode(BarcodeValue);
                if (food != null)
                {
                    var entry = new FoodEntry
                    {
                        Food = food,
                        Quantity = BarcodeQuantity,
                        MealType = SelectedMealType,
                        ConsumedAt = DateTime.Now,
                        IsManualEntry = false
                    };

                    AddEntryToSession(entry);
                    SuccessMessage = $"Aliment '{food.Name}' ajouté avec succès !";
                    
                    // Reset du formulaire
                    BarcodeValue = string.Empty;
                    BarcodeQuantity = 0;
                    ScannedProduct = null;
                }
                else
                {
                    ErrorMessage = "Aucun aliment trouvé pour ce code-barres. Essayez la saisie manuelle.";
                }
            }
            else
            {
                ErrorMessage = "Veuillez saisir un code-barres et une quantité valides.";
            }

            LoadData();
            return Page();
        }

        public async Task<IActionResult> OnPostSearchFoodAsync()
        {
            if (!string.IsNullOrEmpty(SearchTerm))
            {
                try
                {
                    SearchResults = await _foodDatabaseService.SearchFoodByNameAsync(SearchTerm, 10);
                    if (!SearchResults.Any())
                    {
                        ErrorMessage = $"Aucun r�sultat trouv� pour '{SearchTerm}'. Essayez avec d'autres mots-cl�s.";
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur lors de la recherche pour {SearchTerm}", SearchTerm);
                    ErrorMessage = "Erreur lors de la recherche. Veuillez r�essayer.";
                }
            }

            LoadData();
            return Page();
        }

        public IActionResult OnPostAddFromSearch(int index, decimal quantity, MealType mealType)
        {
            // R�cup�rer les r�sultats de recherche depuis la session
            var searchResults = HttpContext.Session.GetObject<List<Food>>("SearchResults") ?? new List<Food>();
            
            if (index >= 0 && index < searchResults.Count && quantity > 0)
            {
                var food = searchResults[index];
                var entry = new FoodEntry
                {
                    Food = food,
                    Quantity = quantity,
                    MealType = mealType,
                    ConsumedAt = DateTime.Now,
                    IsManualEntry = false
                };

                AddEntryToSession(entry);
                SuccessMessage = $"Aliment '{food.Name}' ajout� avec succ�s !";
            }

            LoadData();
            return Page();
        }

        public IActionResult OnPostDeleteEntry(int entryId)
        {
            var entries = HttpContext.Session.GetObject<List<FoodEntry>>("TodayEntries") ?? new List<FoodEntry>();
            var entryToRemove = entries.FirstOrDefault(e => e.Id == entryId);
            
            if (entryToRemove != null)
            {
                entries.Remove(entryToRemove);
                HttpContext.Session.SetObject("TodayEntries", entries);
                SuccessMessage = $"Entrée '{entryToRemove.DisplayName}' supprimée avec succès !";
                _logger.LogInformation("Entrée supprimée: {EntryName} (ID: {EntryId})", entryToRemove.DisplayName, entryId);
            }
            else
            {
                ErrorMessage = "Entrée non trouvée.";
                _logger.LogWarning("Tentative de suppression d'une entrée inexistante: ID {EntryId}", entryId);
            }

            LoadData();
            return Page();
        }

        private void LoadData()
        {
            TodayEntries = GetTodayFoodEntries();
            CalculateMacronutrients();
            
            // Sauvegarder les r�sultats de recherche en session
            if (SearchResults.Any())
            {
                HttpContext.Session.SetObject("SearchResults", SearchResults);
            }
        }

        private void CalculateMacronutrients()
        {
            MacroSummary.TotalCarbohydrates = TodayEntries.Sum(entry => entry.CarbohydratesAmount);
            MacroSummary.TotalProteins = TodayEntries.Sum(entry => entry.ProteinsAmount);
            MacroSummary.TotalLipids = TodayEntries.Sum(entry => entry.LipidsAmount);
        }

        private void AddEntryToSession(FoodEntry entry)
        {
            var entries = HttpContext.Session.GetObject<List<FoodEntry>>("TodayEntries") ?? new List<FoodEntry>();
            entry.Id = entries.Count + 1;
            entries.Add(entry);
            HttpContext.Session.SetObject("TodayEntries", entries);
        }

        private async Task<Food?> GetFoodByBarcode(string barcode)
        {
            try
            {
                return await _foodDatabaseService.GetFoodByBarcodeAsync(barcode);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la r�cup�ration du produit avec le code-barres {Barcode}", barcode);
                return null;
            }
        }

        private List<FoodEntry> GetTodayFoodEntries()
        {
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

            var sessionEntries = HttpContext.Session.GetObject<List<FoodEntry>>("TodayEntries") ?? new List<FoodEntry>();

            return sessionEntries
                .Where(entry => entry.ConsumedAt >= today && entry.ConsumedAt < tomorrow)
                .OrderBy(entry => entry.ConsumedAt)
                .ToList();
        }
    }

    // Extension pour s�rialiser/d�s�rialiser les objets en session
    public static class SessionExtensions
    {
        public static void SetObject<T>(this ISession session, string key, T value)
        {
            session.SetString(key, System.Text.Json.JsonSerializer.Serialize(value));
        }

        public static T? GetObject<T>(this ISession session, string key)
        {
            var value = session.GetString(key);
            return value == null ? default : System.Text.Json.JsonSerializer.Deserialize<T>(value);
        }
    }
}