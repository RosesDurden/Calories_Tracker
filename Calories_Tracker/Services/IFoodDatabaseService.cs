using Calories_Tracker.Models;

namespace Calories_Tracker.Services
{
    public interface IFoodDatabaseService
    {
        Task<Food?> GetFoodByBarcodeAsync(string barcode);
        Task<List<Food>> SearchFoodByNameAsync(string name, int limit = 10);
    }
}