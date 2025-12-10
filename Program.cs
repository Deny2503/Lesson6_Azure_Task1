using System;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Threading.Tasks;
using Microsoft.Azure.Cosmos;

class Program
{


    private const string DatabaseId = "WeatherDB";
    private const string ContainerId = "Cities";

    static async Task Main(string[] args)
    {
        if (string.IsNullOrWhiteSpace(endpointUrl) || string.IsNullOrWhiteSpace(primaryKey))
        {
            Console.WriteLine("Заповни EndpointUrl і PrimaryKey в змінних середовища.");
            return;
        }

        try
        {
            using var client = new CosmosClient(endpointUrl, primaryKey);

            DatabaseResponse dbResponse = await client.CreateDatabaseIfNotExistsAsync(DatabaseId);
            Database database = dbResponse.Database;

            Console.WriteLine($"База {DatabaseId} готова, пробуем создать контейнер...");

            ContainerResponse containerResponse = await database.CreateContainerIfNotExistsAsync(
                id: ContainerId,
                partitionKeyPath: "/cityId"
            );
            Microsoft.Azure.Cosmos.Container container = containerResponse.Container;

            Console.WriteLine("=== WeatherDB Demo ===");

            await AddWeatherDataAsync(container);
            await QueryHotTodayAsync(container);

            Console.WriteLine("Готово. Натисни Enter для виходу...");
            Console.ReadLine();
        }
        catch (CosmosException ex)
        {
            Console.WriteLine("🔥 CosmosException при створенні БД/контейнера:");
            Console.WriteLine($"StatusCode: {ex.StatusCode}");
            Console.WriteLine($"Message:    {ex.Message}");
        }
        catch (Exception ex)
        {
            Console.WriteLine("Загальна помилка:");
            Console.WriteLine(ex);
        }
    }

    private static async Task AddWeatherDataAsync(Microsoft.Azure.Cosmos.Container container)
    {
        string today = DateTime.UtcNow.Date.ToString("yyyy-MM-dd");

        var city1 = new { cityId = "1", name = "Kyiv", temperature = 28, humidity = 60, observationDate = today };
        var city2 = new { cityId = "2", name = "Lviv", temperature = 22, humidity = 70, observationDate = today };
        var city3 = new { cityId = "3", name = "Odesa", temperature = 27, humidity = 65, observationDate = today };
        var city4 = new { cityId = "4", name = "Kharkiv", temperature = 19, humidity = 80, observationDate = today };

        await container.CreateItemAsync(city1, new PartitionKey(city1.cityId));
        await container.CreateItemAsync(city2, new PartitionKey(city2.cityId));
        await container.CreateItemAsync(city3, new PartitionKey(city3.cityId));
        await container.CreateItemAsync(city4, new PartitionKey(city4.cityId));

        Console.WriteLine("Дані про погоду додано.");
    }

    private static async Task QueryHotTodayAsync(Microsoft.Azure.Cosmos.Container container)
    {
        string today = DateTime.UtcNow.Date.ToString("yyyy-MM-dd");

        string sql = "SELECT * FROM c WHERE c.temperature > 25 AND c.observationDate = @today";
        Console.WriteLine("Запит: " + sql);
        Console.WriteLine("Сьогодні: " + today);

        var queryDefinition = new QueryDefinition(sql)
            .WithParameter("@today", today);

        var iterator = container.GetItemQueryIterator<dynamic>(queryDefinition);

        Console.WriteLine("Міста з температурою > 25°C сьогодні:");

        bool any = false;
        while (iterator.HasMoreResults)
        {
            var page = await iterator.ReadNextAsync();
            foreach (var item in page)
            {
                any = true;
                Console.WriteLine(item);
            }
        }

        if (!any)
        {
            Console.WriteLine("Нічого не знайдено.");
        }
    }
}
