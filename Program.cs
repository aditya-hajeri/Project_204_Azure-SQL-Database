using System;
using System.Threading.Tasks;
using Microsoft.Azure.Cosmos;
using System.Net;

public class Program
{
    // REPLACE WITH YOUR ENDPOINT URI AND PRIMARY KEY

    private static readonly string EndpointUri = "https://az204cosmosdbproject2.documents.azure.com:443/";
    private static readonly string PrimaryKey = "ztLSSuK7WtbJwD5134iSjNWPCyu8z3Hpfexe9TU9xe7Zj5DC4hprfcQNB9S6iyZDL3CIaXaACDbE1taiQ==";
    
    // The Cosmos client instance
    private CosmosClient cosmosClient;

    // The database we will create
    private Database database;

    // The container we will create.
    private Container container;

    // The name of the database and container we will create
    private static readonly string databaseId = "SampleDatabase";
    private static readonly string containerId = "SampleContainer";

    public static async Task Main(string[] args)
    {
        try
        {
            Console.WriteLine("Beginning operations...\n");
            Program p = new Program();
            await p.RunAsync();

        }
        catch (CosmosException ce)
        {
            Exception baseException = ce.GetBaseException();
            Console.WriteLine($"{ce.StatusCode} error occurred: {ce.Message}, Base Exception: {baseException.Message}");
        }
        catch (Exception e)
        {
            Console.WriteLine($"Error: {e.Message}");
        }
        finally
        {
            Console.WriteLine("\nEnd of operations.");
        }
    }

    private async Task RunAsync()
    {
        // Create a new Cosmos client
        this.cosmosClient = new CosmosClient(EndpointUri, PrimaryKey, new CosmosClientOptions() { ApplicationName = "CosmosDBDotnetQuickstart" });

        // Ensure the database and container are created
        await this.CreateDatabaseAndContainerAsync();

        // Insert a sample item
        await this.InsertSampleItemAsync();

        // Query the items (optional, but good for testing)
        await this.QueryItemsAsync();
    }

    /// <summary>
    /// Create the database and the container if they don't already exist.
    /// </summary>
    private async Task CreateDatabaseAndContainerAsync()
    {
        // Create a new database
        this.database = await this.cosmosClient.CreateDatabaseIfNotExistsAsync(databaseId);
        Console.WriteLine($"Created Database: {this.database.Id} [0]");

        // Create a new container with a partition key of /id
        this.container = await this.database.CreateContainerIfNotExistsAsync(containerId, "/id");
        Console.WriteLine($"Created Container: {this.container.Id} [0]");
    }

    /// <summary>
    /// Class to represent an item in the container.
    /// </summary>
    public class Item
    {
        public string id { get; set; }
        public string Name { get; set; }
        public int Quantity { get; set; }
        public string PartitionKey { get; set; } // Added for explicit partition key property if needed, though for /id it's often the 'id' field itself.
    }

    /// <summary>
    /// Insert a sample item into the container.
    /// </summary>
    private async Task InsertSampleItemAsync()
    {
        Item newItem = new Item 
        { 
            id = Guid.NewGuid().ToString(), 
            Name = "Sample Item", 
            Quantity = 100,
            PartitionKey = Guid.NewGuid().ToString() // Using a new GUID for partition key to demonstrate distinct items
        };

        try
        {
            // Create item in the container
            // The PartitionKey constructor expects the value of the partition key path for the item.
            // Since our partition key is /id, we use newItem.id as the value.
            Item createdItem = await this.container.CreateItemAsync<Item>(newItem, new PartitionKey(newItem.id));
            Console.WriteLine($"Created item with id: {createdItem.id} [0]");
        }
        catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.Conflict)
        {
            Console.WriteLine($"Item with id: {newItem.id} already exists. [0]");
        }
    }

    /// <summary>
    /// Run a simple query to verify the data.
    /// </summary>
    private async Task QueryItemsAsync()
    {
        var sqlQueryText = "SELECT * FROM c WHERE c.Name = 'Sample Item'";

        Console.WriteLine($"Running query: {sqlQueryText} [0]");

        QueryDefinition queryDefinition = new QueryDefinition(sqlQueryText);
        FeedIterator<Item> queryResultSetIterator = this.container.GetItemQueryIterator<Item>(queryDefinition);

        while (queryResultSetIterator.HasMoreResults)
        {
            FeedResponse<Item> currentResultSet = await queryResultSetIterator.ReadNextAsync();
            foreach (Item item in currentResultSet)
            {
                Console.WriteLine($"\tRead {item.Name} (Quantity: {item.Quantity}) from database. [0]");
            }
        }
    }
}
