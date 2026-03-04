using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Runtime;
using Autodesk.ProcessPower.DataLinks;
using Autodesk.ProcessPower.PlantInstance;
using MongoDB.Bson;
using MongoDB.Driver;
using System.IO;
using Autodesk.ProcessPower.ProjectManager;
using Autodesk.ProcessPower.PnP3dObjects;
using Autodesk.ProcessPower.DataLinks;
using System.Runtime.InteropServices;

public class Plant3DDataExtractor
{
    [CommandMethod("ExtractPlant3DData")]
    public static void ExtractPlant3DData()
    {
        Editor ed = Application.DocumentManager.MdiActiveDocument.Editor;

        try
        {
            // Get Plant 3D Data Manager
            PlantProject currentProject = PlantApplication.CurrentProject;
            DataLinksManager myDlm = DataLinksManager.GetManager(currentProject.GetPnPDatabase(PartEnum.Piping));

            if (myDlm == null)
            {
                ed.WriteMessage("\nFailed to get DataLinksManager.");
                return;
            }

            // Get all components
            var rowIDs = myDlm.GetRowIds(tableId);

            if (rowIDs == null || rowIDs.Count == 0)
            {
                ed.WriteMessage("\nNo Plant 3D components found.");
                return;
            }

            Dictionary<string, List<BsonDocument>> categoryDict = new Dictionary<string, List<BsonDocument>>();

            // 🔥 Parallel processing to improve performance
            Parallel.ForEach(rowIDs, rowID =>
            {
                try
                {
                    var properties = myDlm.GetAllProperties(rowID, true);
                    if (properties == null || properties.Count == 0) return;

                    string category = properties.FirstOrDefault(p =>
                        p.Key.Equals("PnPClassName", StringComparison.OrdinalIgnoreCase)).Value ?? "Unknown Category";

                    string elementType = properties.FirstOrDefault(p =>
                        p.Key.Equals("ElementType", StringComparison.OrdinalIgnoreCase)).Value ?? "Unknown ElementType";

                    var rowData = new BsonDocument
                    {
                        { "ComponentID", rowID },
                        { "Category", category },
                        { "ElementType", elementType }
                    };

                    foreach (var property in properties)
                    {
                        rowData[property.Key.Trim()] = property.Value.Trim();
                    }

                    // 🔒 Ensure thread safety when adding to the dictionary
                    lock (categoryDict)
                    {
                        if (!categoryDict.ContainsKey(category))
                            categoryDict[category] = new List<BsonDocument>();

                        categoryDict[category].Add(rowData);
                    }
                }
                catch (System.Exception ex)
                {
                    LogError($"Error processing row {rowID}: {ex.Message}");
                }
            });

            // ✅ Store to MongoDB (Optimized bulk operations)
            StoreDataToMongoDB(categoryDict, "Plant3DModel", ed);
        }
        catch (System.Exception ex)
        {
            LogError($"General error in ExtractPlant3DData: {ex.Message}");
        }
    }

    private static void StoreDataToMongoDB(Dictionary<string, List<BsonDocument>> categoryDict, string modelName, Editor ed)
    {
        try
        {
            var client = new MongoClient("mongodb://192.168.11.109:27017/");
            var database = client.GetDatabase("Plant3D");
            var collection = database.GetCollection<BsonDocument>(modelName);

            // Fetch all existing categories in a single query
            var existingCategories = collection.Find(new BsonDocument()).ToList();
            List<WriteModel<BsonDocument>> bulkOperations = new List<WriteModel<BsonDocument>>();

            foreach (var category in categoryDict.Keys)
            {
                ed.WriteMessage($"\nProcessing category: {category}");
                var existingCategory = existingCategories.FirstOrDefault(c => c["sheetName"] == category);

                string newVersionKey = "v1";
                if (existingCategory != null)
                {
                    int latestVersion = existingCategory.Names
                        .Where(n => n.StartsWith("v"))
                        .Select(v => int.TryParse(v.Substring(1), out int num) ? num : 0)
                        .DefaultIfEmpty(0)
                        .Max();
                    newVersionKey = "v" + (latestVersion + 1);
                }

                var newComponents = new BsonArray(categoryDict[category]);

                var filter = Builders<BsonDocument>.Filter.Eq("sheetName", category);
                var update = Builders<BsonDocument>.Update.Set(newVersionKey, newComponents);

                bulkOperations.Add(new UpdateOneModel<BsonDocument>(filter, update) { IsUpsert = true });
            }

            if (bulkOperations.Count > 0)
            {
                collection.BulkWrite(bulkOperations);
                ed.WriteMessage($"\nStored {bulkOperations.Count} categories successfully.");
            }
        }
        catch (System.Exception ex)
        {
            LogError($"MongoDB Error: {ex.Message}");
        }
    }

    private static void LogError(string message)
    {
        string logPath = "C:\\AutoCADLogs\\ErrorLog.txt";
        Directory.CreateDirectory(Path.GetDirectoryName(logPath));
        File.AppendAllText(logPath, $"{DateTime.Now}: {message}\n");
    }

}
