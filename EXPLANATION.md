# VeloCycles — Azure Cosmos DB Demo

## 📚 What This Code Does

This is a **C# console application** that demonstrates how to use **Azure Cosmos DB** to store and manage bike products. Think of it as an online bike shop database.

---

## 🚀 Step-by-Step Breakdown

### **1. Connection Setup**
```csharp
CosmosClient client = new CosmosClient(EndpointUri, PrimaryKey);
```
- Connects to the Azure Cosmos DB cloud database
- Like opening a connection to a remote storage system
- Requires an endpoint and security key

### **2. Create Database & Container**
```csharp
Database database = await client.CreateDatabaseIfNotExistsAsync(DatabaseName);
Container container = await database.CreateContainerIfNotExistsAsync(...);
```
- **Database** = like a folder for storing data
- **Container** = like a table for storing documents
- `IfNotExistsAsync` = only create if it doesn't already exist
- **Partition Key** (`/category`) = divides data by bike category (MTB, Road, Urban, Electric) for faster searches

---

### **3. Add Bikes to the Catalog**
```csharp
var bikes = new List<Bike> { /* 4 bikes */ };
foreach (var bike in bikes)
{
    ItemResponse<Bike> response = await container.UpsertItemAsync(bike, ...);
}
```
- Creates 4 different bikes (TrailBlazer, SpeedRacer, CityComfort, ElectroGlide)
- **UpsertItemAsync** = insert if new, or update if already exists
- Each bike is stored as a JSON document in the cloud

**Example bike document:**
```json
{
  "id": "bike-001",
  "name": "TrailBlazer X5",
  "category": "MTB",
  "brand": "VeloCycles",
  "price": 1299.99,
  "stock": 42,
  "features": ["150mm suspension", "Hydraulic brakes", "29-inch wheels"],
  "available": true
}
```

---

### **4. Point Read (Fastest Way to Get Data)**
```csharp
ItemResponse<Bike> readResponse = await container.ReadItemAsync<Bike>(
    id: "bike-002",
    partitionKey: new PartitionKey("Road")
);
```
- Gets a specific bike by its ID and partition key
- **Cheapest operation**: Uses only **1 RU (Request Unit)** for small documents
- Like searching for a specific file by name instead of reading all files

---

### **5. SQL Query (Advanced Search)**
```csharp
var query = new QueryDefinition(
    "SELECT c.name, c.category, c.price, c.stock " +
    "FROM c " +
    "WHERE c.price < @maxPrice AND c.available = true " +
    "ORDER BY c.price"
).WithParameter("@maxPrice", 1500.00);
```
- Uses **SQL** syntax (similar to databases like MySQL)
- Finds bikes under $1,500 that are in stock
- Orders results by price
- Like a search filter on an e-commerce website

---

### **6. Patch Operation (Update Specific Fields)**
```csharp
List<PatchOperation> patches = new()
{
    PatchOperation.Replace("/stock", 38),
    PatchOperation.Add("/lastUpdated", DateTime.UtcNow.ToString("o"))
};
await container.PatchItemAsync<Bike>(id: "bike-001", patchOperations: patches);
```
- Updates only **selected fields** without rewriting the entire document
- More efficient than updating the whole bike document
- Example: only changes the stock number from 42 to 38
- Adds a new field tracking when it was last updated

---

### **7. Aggregation (Summary Statistics)**
```csharp
var aggQuery = new QueryDefinition(
    "SELECT c.category, SUM(c.price * c.stock) AS totalValue " +
    "FROM c " +
    "GROUP BY c.category"
);
```
- **Groups** bikes by category
- **Calculates** total stock value per category
- Example result:
  - MTB → $54,597.58
  - Road → $44,999.82
  - Urban → $52,499.25
  - Electric → $98,997.70

---

## 📊 Key Concepts

| Concept | Explanation |
|---------|-------------|
| **CosmosClient** | Your connection to Azure Cosmos DB |
| **Database** | Container for all your data |
| **Container** | Where your documents are stored |
| **Document** | A single record (like a bike) stored as JSON |
| **Partition Key** | Divides data to improve search speed |
| **RU (Request Unit)** | Cloud cost metric - simpler operations cost fewer RUs |
| **UpsertItemAsync** | Insert or update operation |
| **PatchItemAsync** | Update only specific fields |
| **SQL Query** | Search with conditions and filters |

---

## 💡 Why Use This?

✅ **Cloud Storage** - No need to manage servers  
✅ **Flexible Schema** - Different bike types can have different fields  
✅ **Global Distribution** - Data served from nearest location  
✅ **Fast Queries** - Optimized for quick searches  
✅ **Pay-Per-Use** - Only pay for what you use (RUs)  

---

## 🎯 Real-World Example Scenario

**Your bike shop website:**
1. Customer browses bikes → **SQL Query** finds all bikes under $2000
2. Customer clicks on one → **Point Read** shows details instantly
3. Customer buys one → **Patch Operation** reduces stock count
4. Manager checks dashboard → **Aggregation Query** shows total inventory value

---

## 📝 Data Models Used

### `Bike` Class
Represents one bike product with properties like id, name, category, price, stock, etc.

### `StockReport` Class
Used only for displaying aggregation results (category + total value).

---

## ⚙️ What You Need to Run This

1. **Azure Cosmos DB Account** (free trial available)
2. **Connection details** in the code:
   - `EndpointUri` - your Cosmos DB URL
   - `PrimaryKey` - your security key
3. **.NET 8 SDK** installed on your computer
4. **Newtonsoft.Json** NuGet package (for data formatting)

---

## 🔑 Key Takeaways for Students

1. **Cloud databases** store data online, accessible from anywhere
2. **Partition keys** make searches faster by dividing data
3. **Point reads** are faster and cheaper than queries
4. **SQL queries** make complex searches easy
5. **Patch operations** are more efficient than full document updates
6. **JSON format** stores flexible, semi-structured data
