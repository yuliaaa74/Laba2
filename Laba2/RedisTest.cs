using StackExchange.Redis;
using System;
using System.Threading.Tasks;

public static class RedisTest
{
    private const string RedisConnectionString = "localhost:6379"; 

    public static async Task RunRedisTestsAsync()
    {
       
        Console.WriteLine("--- 6. Redis Test (База Ключ-Значення) ---");
    

        try
        {
            
            var redis = ConnectionMultiplexer.Connect(RedisConnectionString);
            var db = redis.GetDatabase();

            
            string stockKey = "stock:ingredient:mozarella";

           
            Console.Write("1. SET: Ініціалізація запасу моцарели... ");
            bool setSuccess = await db.StringSetAsync(stockKey, 50);
            Console.WriteLine($"Успішно: {setSuccess}");

            
            Console.Write("2. GET: Поточний залишок... ");
            RedisValue initialStock = await db.StringGetAsync(stockKey);
            Console.WriteLine($"{initialStock} кг");

           
            Console.Write("3. DECR: Списання 3 кг моцарели... ");
            
            long currentStock = await db.StringDecrementAsync(stockKey, 3);
            Console.WriteLine($"Залишок після списання: {currentStock} кг");

            
            string menuKey = "cache:daily:menu";
            string menuData = "{\"dish\": \"Фірмовий бургер\", \"price\": 18.50}";

          
            await db.StringSetAsync(menuKey, menuData, TimeSpan.FromSeconds(60));
            Console.WriteLine("4. SET (TTL): Меню кешовано на 60 секунд.");

           
            bool delSuccess = await db.KeyDeleteAsync(stockKey);
            Console.WriteLine($"5. DEL: Видалення ключа {stockKey}... Успішно: {delSuccess}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\nПОМИЛКА REDIS: Переконайтеся, що Redis Server запущений (типовий порт 6379). {ex.Message}");
        }
    }
}