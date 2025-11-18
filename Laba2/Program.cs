using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Microsoft.Data.SqlClient;
using MongoDB.Driver;
using MongoDB.Bson;
using System.Threading.Tasks; 
using System.Text;

public class Ingredient
{
    public int IngredientId { get; set; }
    public string Name { get; set; }
    public double Quantity { get; set; }
    public string Unit { get; set; }
}


public class MongoMenuItem
{
    public ObjectId Id { get; set; }
    public int MenuItemId { get; set; }
    public int CategoryId { get; set; }
    public string Name { get; set; }
    public double Price { get; set; }
   
    public List<Ingredient> Ingredients { get; set; } = new List<Ingredient>();
}


public class PerformanceTest
{
    private const int NumRecords = 10000; 
    private const int NumIngredientsPerItem = 5; 

    
    private const string SqlConnectionString =
        "Server=DESKTOP-G44M1FL\\SQLEXPRESS;Database=RestaurantMgmt;Trusted_Connection=True;TrustServerCertificate=True;";
    
    private const string MongoConnectionString = "mongodb://localhost:27017";
    private const string MongoDbName = "LabRestaurantMenu";

    
    private static readonly List<Ingredient> TestIngredients = new List<Ingredient>
    {
        new Ingredient { IngredientId = 1, Name = "Борошно", Unit = "кг" },
        new Ingredient { IngredientId = 2, Name = "Цукор", Unit = "кг" },
        new Ingredient { IngredientId = 3, Name = "Молоко", Unit = "л" },
        new Ingredient { IngredientId = 4, Name = "Яйця", Unit = "шт" },
        new Ingredient { IngredientId = 5, Name = "Помідори", Unit = "кг" },
        new Ingredient { IngredientId = 6, Name = "Сир Пармезан", Unit = "кг" },
    };

   
    public static void TestSql()
    {
       
        Console.WriteLine("--- 4. SQL Server Test (Нормалізований Рецепт) ---");
        

        using (var connection = new SqlConnection(SqlConnectionString))
        {
            try
            {
                connection.Open();

               
                using (var cmd = connection.CreateCommand())
                {
                    
                    cmd.CommandText = "DELETE FROM dbo.MenuItemIngredients; DELETE FROM dbo.MenuItems;";
                    cmd.ExecuteNonQuery();
                    Console.WriteLine("SQL: Таблиці MenuItems та MenuItemIngredients очищено.");
                }

               
                var stopwatch = Stopwatch.StartNew();

                for (int i = 1; i <= NumRecords; i++)
                {
                    int menuItemId = 0;

                   
                    using (var cmd = connection.CreateCommand())
                    {
                        cmd.CommandText =
                            "INSERT INTO MenuItems (MenuId, CategoryId, Name, Price) " + // Додали MenuId
                            "OUTPUT INSERTED.MenuItemId VALUES (@MenuId, @CategoryId, @Name, @Price)";

                       
                        cmd.Parameters.AddWithValue("@MenuId", 1);
                        cmd.Parameters.AddWithValue("@CategoryId", 5);
                        cmd.Parameters.AddWithValue("@Name", $"SQL_Dish_{i}");
                        cmd.Parameters.AddWithValue("@Price", 10.00 + (i % 20));

                        
                        menuItemId = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    
                    for (int j = 0; j < NumIngredientsPerItem; j++)
                    {
                        using (var cmd = connection.CreateCommand())
                        {
                            cmd.CommandText = "INSERT INTO MenuItemIngredients (MenuItemId, IngredientId, Quantity) VALUES (@MenuItemId, @IngredientId, @Quantity)";

                            cmd.Parameters.AddWithValue("@MenuItemId", menuItemId);
                            cmd.Parameters.AddWithValue("@IngredientId", TestIngredients[j % TestIngredients.Count].IngredientId);
                            cmd.Parameters.AddWithValue("@Quantity", 0.1 + (i % 10) / 10.0);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }

                stopwatch.Stop();
                Console.WriteLine($"\n--- РЕЗУЛЬТАТИ ШВИДКОДІЇ SQL ---");
                Console.WriteLine($"Вставка ({NumRecords} страв / {NumRecords * (1 + NumIngredientsPerItem)} INSERTs): {stopwatch.Elapsed.TotalSeconds:F4} seconds");

                 
                stopwatch.Restart();
                int rowsCount = 0;
                using (var cmd = connection.CreateCommand())
                {
                    
                    cmd.CommandText = @"
                    SELECT mi.Name, ing.Name, mii.Quantity
                    FROM MenuItems mi
                    JOIN MenuItemIngredients mii ON mi.MenuItemId = mii.MenuItemId
                    JOIN Ingredients ing ON mii.IngredientId = ing.IngredientId
                    WHERE mi.CategoryId = 5;";

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            rowsCount++;
                        }
                    }
                }
                stopwatch.Stop();
                Console.WriteLine($"Вибірка (SELECT з 2 JOINs, {rowsCount} записів): {stopwatch.Elapsed.TotalSeconds:F4} seconds");
            }
            catch (SqlException ex)
            {
                Console.WriteLine($"\nПОМИЛКА SQL: Переконайтеся, що SQL Server працює та connection string вірний. {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\nКРИТИЧНА ПОМИЛКА: {ex.Message}");
            }
        }
    }

    
    public static async Task TestMongoAsync()
    {
       
        Console.WriteLine("--- 3. MongoDB Test (Денормалізований Вбудований Рецепт) ---");
       

        try
        {
            var client = new MongoClient(MongoConnectionString);
            var database = client.GetDatabase(MongoDbName);
            var collection = database.GetCollection<MongoMenuItem>("Menu");

            
            await database.DropCollectionAsync("Menu");
            Console.WriteLine("MongoDB: Колекцію Menu очищено.");

           
            var menuItems = new List<MongoMenuItem>();
            for (int i = 1; i <= NumRecords; i++)
            {
                var item = new MongoMenuItem
                {
                    MenuItemId = i + 100000,
                    CategoryId = 5,
                    Name = $"Mongo_Dish_{i}",
                    Price = 10.00 + (i % 20),
                };

               
                for (int j = 0; j < NumIngredientsPerItem; j++)
                {
                    var baseIngredient = TestIngredients[j % TestIngredients.Count];
                    item.Ingredients.Add(new Ingredient
                    {
                        IngredientId = baseIngredient.IngredientId,
                        Name = baseIngredient.Name,
                        Quantity = 0.1 + (i % 10) / 10.0,
                        Unit = baseIngredient.Unit
                    });
                }
                menuItems.Add(item);
            }

            var stopwatch = Stopwatch.StartNew();
            
            await collection.InsertManyAsync(menuItems);
            stopwatch.Stop();

            Console.WriteLine($"\n--- РЕЗУЛЬТАТИ ШВИДКОДІЇ MONGODB ---");
            Console.WriteLine($"Вставка ({NumRecords} Документів / 1 Batch): {stopwatch.Elapsed.TotalSeconds:F4} seconds");

            
            var indexModel = new CreateIndexModel<MongoMenuItem>(Builders<MongoMenuItem>.IndexKeys.Ascending(x => x.CategoryId));
            await collection.Indexes.CreateOneAsync(indexModel);

           
            stopwatch.Restart();
            var filter = Builders<MongoMenuItem>.Filter.Eq(m => m.CategoryId, 5);

            
            var results = await collection.Find(filter).ToListAsync();

            
            int totalIngredientCount = results.Sum(r => r.Ingredients.Count);

            stopwatch.Stop();
            Console.WriteLine($"Вибірка (SELECT фільтр, {results.Count} документів): {stopwatch.Elapsed.TotalSeconds:F4} seconds");
            Console.WriteLine($"(У результаті було отримано {totalIngredientCount} вбудованих інгредієнтів)");
        }
        catch (MongoException ex)
        {
            Console.WriteLine($"\nПОМИЛКА MONGODB: Переконайтеся, що MongoDB Server запущений. {ex.Message}");
        }
        catch (TimeoutException)
        {
            Console.WriteLine("\nПОМИЛКА MONGODB: Час очікування підключення вичерпано. Перевірте, чи запущено MongoDB.");
        }
    }

    public static async Task Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
       
        TestSql();
        await TestMongoAsync();
        await RedisTest.RunRedisTestsAsync();
        Console.WriteLine("\n\n--- ТЕСТУВАННЯ ЗАВЕРШЕНО ---");
        Console.WriteLine("Порівняйте часові показники Insert та Select для обох баз.");
    }
}