using Microsoft.Azure.Cosmos;

// ============================================================
//  VeloCycles — Azure Cosmos DB Demo (AZ-204)
//  Bike retailer example — pedagogical C# project
// ============================================================

// --- Configuration (replace with your Cosmos DB account values) ---
const string EndpointUri   = "https://xxxxxx-cosmos.documents.azure.com:443/";
const string PrimaryKey    = "xxxxxxxxxx";
const string DatabaseName  = "VeloCyclesDB";
const string ContainerName = "Products";

Console.WriteLine("🚴 VeloCycles — Azure Cosmos DB Demo");
Console.WriteLine("======================================\n");

// ── 1. Create CosmosClient ────────────────────────────────────
CosmosClient client = new CosmosClient(EndpointUri, PrimaryKey, new CosmosClientOptions
{
    ApplicationName = "VeloCyclesApp"
});

// ── 2. Create database and container ─────────────────────────
Console.WriteLine("📦 Creating database and container...");

Database database = await client.CreateDatabaseIfNotExistsAsync(DatabaseName);
Console.WriteLine($"   ✅ Database : {database.Id}");

Container container = await database.CreateContainerIfNotExistsAsync(
    id: ContainerName,
    partitionKeyPath: "/category"    // Partition by bike category
);
Console.WriteLine($"   ✅ Container: {container.Id}\n");

// ── 3. Add bikes to the catalog (UpsertItemAsync) ─────────────
Console.WriteLine("➕ Adding bikes to the catalog...");

var bikes = new List<Bike>
{
    new Bike {
        id       = "bike-001",
        name     = "TrailBlazer X5",
        category = "MTB",
        brand    = "VeloCycles",
        price    = 1299.99m,
        stock    = 42,
        features = new[] { "150mm suspension", "Hydraulic brakes", "29-inch wheels" },
        available = true
    },
    new Bike {
        id       = "bike-002",
        name     = "SpeedRacer Pro",
        category = "Road",
        brand    = "VeloCycles",
        price    = 2499.99m,
        stock    = 18,
        features = new[] { "Carbon frame", "Shimano Ultegra", "Aero 35mm wheels" },
        available = true
    },
    new Bike {
        id       = "bike-003",
        name     = "CityComfort 7",
        category = "Urban",
        brand    = "VeloCycles",
        price    = 699.99m,
        stock    = 75,
        features = new[] { "7-speed", "Rear rack", "Integrated lighting" },
        available = true
    },
    new Bike {
        id       = "bike-004",
        name     = "ElectroGlide E1",
        category = "Electric",
        brand    = "VeloCycles",
        price    = 3299.99m,
        stock    = 30,
        features = new[] { "500Wh battery", "120km range", "Bosch motor" },
        available = true
    }
};

foreach (var bike in bikes)
{
    ItemResponse<Bike> response = await container.UpsertItemAsync(
        bike,
        new PartitionKey(bike.category)
    );
    Console.WriteLine($"   ✅ {bike.name,-20} ({bike.category,-8}) {bike.price,10:C}  [RU: {response.RequestCharge}]");
}

// ── 4. Point read by id + partition key ───────────────────────
// This is the cheapest possible operation: exactly 1 RU for a 1 KB item.
Console.WriteLine("\n🔍 Point read — bike-002 (Road partition)...");

ItemResponse<Bike> readResponse = await container.ReadItemAsync<Bike>(
    id: "bike-002",
    partitionKey: new PartitionKey("Road")
);

Bike found = readResponse.Resource;
Console.WriteLine($"   Found   : {found.name}");
Console.WriteLine($"   Price   : {found.price:C}");
Console.WriteLine($"   Features: {string.Join(", ", found.features)}");
Console.WriteLine($"   RU cost : {readResponse.RequestCharge} RU");

// ── 5. SQL query — bikes available under $1,500 ───────────────
Console.WriteLine("\n🔎 SQL query — bikes under $1,500 and in stock:");

var query = new QueryDefinition(
    "SELECT c.name, c.category, c.price, c.stock " +
    "FROM c " +
    "WHERE c.price < @maxPrice AND c.available = true " +
    "ORDER BY c.price"
).WithParameter("@maxPrice", 1500.00);

using FeedIterator<Bike> iterator = container.GetItemQueryIterator<Bike>(query);
while (iterator.HasMoreResults)
{
    FeedResponse<Bike> page = await iterator.ReadNextAsync();
    foreach (var bike in page)
    {
        Console.WriteLine($"   🚴 {bike.name,-20} | {bike.category,-8} | {bike.price,10:C} | Stock: {bike.stock}");
    }
}

// ── 6. Patch — partial stock update ──────────────────────────
// PatchItemAsync updates only specified fields — no full document rewrite needed.
Console.WriteLine("\n✏️  Partial update — decrement stock of TrailBlazer X5...");

List<PatchOperation> patches = new()
{
    PatchOperation.Replace("/stock", 38),
    PatchOperation.Add("/lastUpdated", DateTime.UtcNow.ToString("o"))
};

await container.PatchItemAsync<Bike>(
    id: "bike-001",
    partitionKey: new PartitionKey("MTB"),
    patchOperations: patches
);
Console.WriteLine("   ✅ Stock updated: 42 → 38 units");

// ── 7. Aggregation — total stock value per category ───────────
Console.WriteLine("\n📊 Total stock value by category:");

var aggQuery = new QueryDefinition(
    "SELECT c.category, SUM(c.price * c.stock) AS totalValue " +
    "FROM c " +
    "GROUP BY c.category"
);

using FeedIterator<StockReport> aggIterator = container.GetItemQueryIterator<StockReport>(aggQuery);
while (aggIterator.HasMoreResults)
{
    FeedResponse<StockReport> page = await aggIterator.ReadNextAsync();
    foreach (var report in page)
    {
        Console.WriteLine($"   📦 {report.category,-12} → {report.totalValue:C}");
    }
}

Console.WriteLine("\n✅ VeloCycles demo completed successfully!");
Console.WriteLine("   Key takeaways:");
Console.WriteLine("   → Flexible schema: each bike category has its own fields");
Console.WriteLine("   → Point reads are cheapest: always provide id + partitionKey");
Console.WriteLine("   → PatchItemAsync: update specific fields without rewriting the document");
Console.WriteLine("   → SQL queries: familiar syntax, cross-partition or single-partition");

// ============================================================
//  Data models
// ============================================================

/// <summary>
/// Represents a bike product in the Cosmos DB catalog.
/// The 'category' property is the partition key.
/// </summary>
public class Bike
{
    public string   id        { get; set; } = "";
    public string   name      { get; set; } = "";
    public string   category  { get; set; } = "";   // partition key
    public string   brand     { get; set; } = "";
    public decimal  price     { get; set; }
    public int      stock     { get; set; }
    public string[] features  { get; set; } = Array.Empty<string>();  // flexible per category
    public bool     available { get; set; }
}

/// <summary>
/// Projection model for the GROUP BY aggregation query.
/// </summary>
public class StockReport
{
    public string  category   { get; set; } = "";
    public decimal totalValue { get; set; }
}