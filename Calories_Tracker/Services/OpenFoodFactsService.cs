using System.Text.Json;
using System.Text.Json.Serialization;
using Calories_Tracker.Models;

namespace Calories_Tracker.Services
{
    public class OpenFoodFactsService : IFoodDatabaseService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<OpenFoodFactsService> _logger;
        private const string BaseUrl = "https://world.openfoodfacts.org/api/v0";

        public OpenFoodFactsService(HttpClient httpClient, ILogger<OpenFoodFactsService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
            _httpClient.DefaultRequestHeaders.Add("User-Agent", "CaloriesTracker/1.0 (contact@caloriestracker.app)");
        }

        public async Task<Food?> GetFoodByBarcodeAsync(string barcode)
        {
            try
            {
                var url = $"{BaseUrl}/product/{barcode}.json";
                _logger.LogInformation("Appel API OpenFoodFacts: {Url}", url);
                
                var response = await _httpClient.GetAsync(url);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Échec de récupération du produit avec le code-barres {Barcode}: {StatusCode}", barcode, response.StatusCode);
                    return null;
                }

                var json = await response.Content.ReadAsStringAsync();
                _logger.LogInformation("Réponse API pour {Barcode}: {JsonLength} caractères", barcode, json.Length);
                
                var openFoodFactsResponse = JsonSerializer.Deserialize<OpenFoodFactsResponse>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (openFoodFactsResponse?.Status != 1 || openFoodFactsResponse.Product == null)
                {
                    _logger.LogInformation("Produit non trouvé pour le code-barres {Barcode}. Status: {Status}", barcode, openFoodFactsResponse?.Status);
                    return null;
                }

                var food = MapToFood(openFoodFactsResponse.Product, barcode);
                _logger.LogInformation("Produit mappé: {FoodName}, Catégorie: {Category}", food?.Name, food?.Category);
                return food;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la r�cup�ration du produit avec le code-barres {Barcode}", barcode);
                return null;
            }
        }

        public async Task<List<Food>> SearchFoodByNameAsync(string name, int limit = 10)
        {
            try
            {
                var url = $"{BaseUrl}/cgi/search.pl?search_terms={Uri.EscapeDataString(name)}&search_simple=1&action=process&json=1&page_size={limit}";
                var response = await _httpClient.GetAsync(url);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("�chec de recherche pour '{Name}': {StatusCode}", name, response.StatusCode);
                    return new List<Food>();
                }

                var json = await response.Content.ReadAsStringAsync();
                var searchResponse = JsonSerializer.Deserialize<OpenFoodFactsSearchResponse>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (searchResponse?.Products == null)
                {
                    return new List<Food>();
                }

                return searchResponse.Products
                    .Where(p => !string.IsNullOrEmpty(p.ProductName))
                    .Select(p => MapToFood(p, p.Code))
                    .Where(f => f != null)
                    .ToList()!;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la recherche pour '{Name}'", name);
                return new List<Food>();
            }
        }

        private Food? MapToFood(OpenFoodFactsProduct product, string? barcode)
        {
            _logger.LogInformation("Mapping produit - ProductName: '{ProductName}', GenericName: '{GenericName}', Categories: '{Categories}'", 
                product?.ProductName, product?.GenericName, product?.Categories);

            if (product == null)
            {
                _logger.LogWarning("Produit est null");
                return null;
            }

            // Récupérer le nom du produit (prioriser le français)
            var productName = product.ProductNameFr ?? product.ProductName ?? product.GenericNameFr ?? product.GenericName ?? $"Produit {barcode}";
            if (string.IsNullOrWhiteSpace(productName) || productName == "Produit inconnu")
            {
                _logger.LogWarning("Nom de produit vide ou générique pour le code-barres {Barcode}", barcode);
                productName = $"Produit {barcode}";
            }

            // Ajouter la marque si disponible
            if (!string.IsNullOrWhiteSpace(product.Brands))
            {
                var brand = product.Brands.Split(',')[0].Trim();
                if (!productName.Contains(brand, StringComparison.OrdinalIgnoreCase))
                {
                    productName = $"{brand} {productName}";
                }
            }

            // Récupérer la catégorie
            var category = "Non classé";
            if (!string.IsNullOrWhiteSpace(product.Categories))
            {
                var categories = product.Categories.Split(',', StringSplitOptions.RemoveEmptyEntries);
                if (categories.Length > 0)
                {
                    category = categories[0].Trim();
                    // Nettoyer les préfixes de langue (ex: "en:beverages" -> "beverages")
                    if (category.Contains(':'))
                    {
                        category = category.Split(':').LastOrDefault()?.Trim() ?? category;
                    }
                }
            }

            // Conversion des valeurs nutritionnelles (OpenFoodFacts donne pour 100g)
            var carbs = 0m;
            var proteins = 0m;
            var fat = 0m;
            var calories = 0m;

            if (product.Nutriments != null)
            {
                carbs = ParseNutrientValue(product.Nutriments.Carbohydrates100g);
                proteins = ParseNutrientValue(product.Nutriments.Proteins100g);
                fat = ParseNutrientValue(product.Nutriments.Fat100g);
                
                // Essayer différentes sources pour les calories
                calories = ParseNutrientValue(product.Nutriments.EnergyKcal100g);
                if (calories == 0)
                {
                    // Convertir depuis kJ si nécessaire (1 kcal = 4.184 kJ)
                    var energyKj = ParseNutrientValue(product.Nutriments.EnergyKj100g);
                    if (energyKj > 0)
                    {
                        calories = energyKj / 4.184m;
                    }
                    else
                    {
                        // Estimation simple : 4 kcal/g glucides, 4 kcal/g protéines, 9 kcal/g lipides
                        calories = (carbs * 4) + (proteins * 4) + (fat * 9);
                    }
                }
                
                _logger.LogInformation("Valeurs nutritionnelles - Carbs: {Carbs}, Proteins: {Proteins}, Fat: {Fat}, Calories: {Calories}", 
                    carbs, proteins, fat, calories);
            }
            else
            {
                _logger.LogWarning("Nutriments manquants pour le produit {Barcode}", barcode);
            }

            var food = new Food
            {
                Id = 0,
                Name = CleanProductName(productName),
                CarbohydratesPer100g = carbs,
                ProteinsPer100g = proteins,
                LipidsPer100g = fat,
                CaloriesPer100g = calories,
                Category = category
            };

            _logger.LogInformation("Food créé: {FoodName} ({Category})", food.Name, food.Category);
            return food;
        }

        private static decimal ParseNutrientValue(object? value)
        {
            if (value == null) return 0;

            return value switch
            {
                decimal d => d,
                double db => (decimal)db,
                float f => (decimal)f,
                int i => (decimal)i,
                string s when decimal.TryParse(s, out var result) => result,
                JsonElement element when element.ValueKind == JsonValueKind.Number => element.GetDecimal(),
                _ => 0
            };
        }

        private static string CleanProductName(string name)
        {
            // Nettoyer le nom du produit (supprimer les caract�res sp�ciaux, limiter la longueur)
            return name.Length > 100 ? name[..100] : name;
        }
    }

    // Classes pour d�s�rialiser la r�ponse OpenFoodFacts
    public class OpenFoodFactsResponse
    {
        public int Status { get; set; }
        public OpenFoodFactsProduct? Product { get; set; }
    }

    public class OpenFoodFactsSearchResponse
    {
        public int Count { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public List<OpenFoodFactsProduct>? Products { get; set; }
    }

    public class OpenFoodFactsProduct
    {
        public string? Code { get; set; }
        
        [JsonPropertyName("product_name")]
        public string? ProductName { get; set; }
        
        [JsonPropertyName("product_name_fr")]
        public string? ProductNameFr { get; set; }
        
        [JsonPropertyName("generic_name")]
        public string? GenericName { get; set; }
        
        [JsonPropertyName("generic_name_fr")]
        public string? GenericNameFr { get; set; }
        
        public string? Categories { get; set; }
        
        [JsonPropertyName("categories_tags")]
        public List<string>? CategoriesTags { get; set; }
        
        public OpenFoodFactsNutriments? Nutriments { get; set; }
        
        [JsonPropertyName("brands")]
        public string? Brands { get; set; }
    }

    public class OpenFoodFactsNutriments
    {
        [JsonPropertyName("carbohydrates_100g")]
        public object? Carbohydrates100g { get; set; }
        
        [JsonPropertyName("proteins_100g")]
        public object? Proteins100g { get; set; }
        
        [JsonPropertyName("fat_100g")]
        public object? Fat100g { get; set; }
        
        [JsonPropertyName("energy-kcal_100g")]
        public object? EnergyKcal100g { get; set; }
        
        // Alternatives names pour l'énergie
        [JsonPropertyName("energy_100g")]
        public object? Energy100g { get; set; }
        
        [JsonPropertyName("energy-kj_100g")]
        public object? EnergyKj100g { get; set; }
    }
}