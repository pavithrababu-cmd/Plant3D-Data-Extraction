using System;
using System.Collections.Generic;
using System.Linq;
using MongoDB.Driver;
using MongoDB.Bson;
using Autodesk.AutoCAD.Runtime;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.EditorInput;
using System.Windows.Forms;


[assembly: CommandClass(typeof(CompareWithDB.VersionComparison1))]


namespace CompareWithDB
{
    public class VersionComparison1
    {
        // Database and collection names
        private static readonly string databaseName = "Plant3D";
        private static readonly string version1Collection = "Version1";
        private static readonly string version2Collection = "Version2";

        // MongoDB objects
        private static IMongoDatabase db;
        private static IMongoCollection<BsonDocument> version1Col;
        private static IMongoCollection<BsonDocument> version2Col;

        // Static Constructor - Initializes MongoDB Connection
        static VersionComparison1()
        {
            try
            {
                // Retrieve MongoDB credentials from environment variables
                string username = Environment.GetEnvironmentVariable("MONGO_USERNAME") ?? "Pavithra";
                string password = Environment.GetEnvironmentVariable("MONGO_PASSWORD") ?? "Usam%402024";  // Ensure password is URL-encoded
                string clusterUrl = "cluster0.mongodb.net";  // Change if your Atlas cluster URL is different

                // Construct the MongoDB connection string
                string connectionString = $"mongodb+srv://{username}:{password}@{clusterUrl}/{databaseName}?retryWrites=true&w=majority";

                // Initialize MongoDB Client with timeout settings
                var settings = MongoClientSettings.FromUrl(new MongoUrl(connectionString));
                settings.ConnectTimeout = TimeSpan.FromSeconds(30);
                settings.ServerSelectionTimeout = TimeSpan.FromSeconds(30);

                var client = new MongoClient(settings);
                db = client.GetDatabase(databaseName);

                // Initialize Collections
                version1Col = db.GetCollection<BsonDocument>(version1Collection);
                version2Col = db.GetCollection<BsonDocument>(version2Collection);

                Console.WriteLine("✅ MongoDB Connection Successful!");
            }
            catch (System.Exception ex)
            {
                Console.WriteLine($"❌ MongoDB Connection Failed: {ex.Message}");
            }
        }

        [CommandMethod("COMPARE_WITH_DB")]
        public static void CompareModelVersions()
        {
            Document doc = Autodesk.AutoCAD.ApplicationServices.Application.DocumentManager.MdiActiveDocument;
            if (doc == null) return; 

            Editor ed = doc.Editor;
            ed.WriteMessage("\nCapturing Version 1 (Initial State)...");

            // Step 1: Fetch and Store Initial Model Data in MongoDB
            var version1Data = FetchAllData();
            if (version1Data.Count == 0)
            {
                ed.WriteMessage("\nNo data captured for Version 1. Exiting.");
                return;
            }
            StoreDataInMongoDB(version1Col, version1Data);

            ed.WriteMessage("\nVersion 1 saved. Modify the model and press ENTER to capture Version 2...");

            // Step 2: Wait for User Modification
            PromptStringOptions options = new PromptStringOptions("\nPress ENTER after modifying the model...");
            options.AllowSpaces = true;
            ed.GetString(options);

            ed.WriteMessage("\nCapturing Version 2 (After Modifications)...");

            // Step 3: Fetch and Store Modified Model Data in MongoDB
            var version2Data = FetchAllData();
            if (version2Data.Count == 0)
            {
                ed.WriteMessage("\nNo data captured for Version 2. Exiting.");
                return;
            }
            StoreDataInMongoDB(version2Col, version2Data);

            // Step 4: Compare Versions and Output Results
            ed.WriteMessage("\nComparing Versions...");
            List<string> changes = CompareVersions();
            if (changes.Count > 0)
            {
                ed.WriteMessage("\nModel Comparison Results:\n" + string.Join("\n", changes));
            }
            else
            {
                ed.WriteMessage("\nNo differences found between Version 1 and Version 2.");
            }
        }

        private static List<Dictionary<string, string>> FetchAllData()
        {
            List<Dictionary<string, string>> modelData = new List<Dictionary<string, string>>();
            MessageBox.Show($"{modelData}");

            // Dummy Example Data - Replace with real function fetching Plant3D data
            Random rand = new Random();
            for (int i = 1; i <= 5; i++)
            {
                modelData.Add(new Dictionary<string, string>
                {
                    { "ComponentID", i.ToString() },
                    { "ComponentType", "Pipe" },
                    { "Diameter", (rand.Next(100, 500)).ToString() },
                    { "Material", "Steel" }
                });
            }
            return modelData;
        }

        private static void StoreDataInMongoDB(IMongoCollection<BsonDocument> collection, List<Dictionary<string, string>> data)
        {
            try
            {
                //MessageBox.Show($"{data}");
                collection.DeleteMany(FilterDefinition<BsonDocument>.Empty); // Clear previous data
                List<BsonDocument> documents = data.Select(d => new BsonDocument(d)).ToList();
                MessageBox.Show($"{documents}");
                collection.InsertMany(documents);
                Console.WriteLine("Data stored in MongoDB successfully!");
            }
            catch (System.Exception ex)
            {
                Console.WriteLine($" Error storing data: {ex.Message}");
            }
        }

        private static List<string> CompareVersions()
        {
            List<string> changes = new List<string>();

            try
            {
                var version1Docs = version1Col.Find(FilterDefinition<BsonDocument>.Empty).ToList();
                var version2Docs = version2Col.Find(FilterDefinition<BsonDocument>.Empty).ToList();

                Dictionary<string, BsonDocument> version1Data = version1Docs.ToDictionary(d => d["ComponentID"].AsString);
                Dictionary<string, BsonDocument> version2Data = version2Docs.ToDictionary(d => d["ComponentID"].AsString);

                // Find Added Components
                foreach (var key in version2Data.Keys.Except(version1Data.Keys))
                {
                    changes.Add($"New Component Added: ID {key}");
                }

                // Find Modified Components
                foreach (var key in version1Data.Keys.Intersect(version2Data.Keys))
                {
                    foreach (var field in version2Data[key].Elements)
                    {
                        string fieldName = field.Name;
                        string oldValue = version1Data[key].Contains(fieldName) ? version1Data[key][fieldName].ToString() : "N/A";
                        string newValue = field.Value.ToString();

                        if (oldValue != newValue)
                        {
                            changes.Add($"Component {key} - {fieldName} changed: {oldValue} -> {newValue}");
                        }
                    }
                }

                // Find Removed Components
                foreach (var key in version1Data.Keys.Except(version2Data.Keys))
                {
                    changes.Add($"Component Removed: ID {key}");
                }
            }
            catch (System.Exception ex)
            {
                Console.WriteLine($" Error comparing versions: {ex.Message}");
            }

            return changes;
        }
    }
}
