using System;
using System.Collections.Generic;
using System.Text;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Runtime;
using Autodesk.ProcessPower.DataLinks;
using Autodesk.ProcessPower.PlantInstance;
using MongoDB.Driver;
using MongoDB.Bson;
using Autodesk.ProcessPower.DataObjects;
using Autodesk.ProcessPower.ProjectManager;
using System.Threading.Tasks;
using System.Linq;
using System.Windows.Forms;
using Autodesk.ProcessPower.PnP3dDataLinks;
using System.Security.Cryptography;
using Application = Autodesk.AutoCAD.ApplicationServices.Application;
using Autodesk.ProcessPower.DataObjects.DbEngine;
using System.Data.SqlClient;


[assembly: CommandClass(typeof(DataManagerCon.DataManageCon))]

namespace DataManagerCon
{
    public class DataManageCon
    {
        [CommandMethod("FetchAllPlant3DData")]
        public void FetchAllPlant3DData()
        {
            // Get the active AutoCAD document
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Editor ed = doc.Editor;

            try
            {
                FetchAndStoreData(doc);
            }
            catch (System.Exception ex)
            {
                ed.WriteMessage($"\nError: {ex.Message}");
            }
        }

        private void FetchAndStoreData(Document doc)
        {
            DocumentLock docLock = doc.LockDocument(); // Lock document
            using (docLock)
            {
                Database db = doc.Database;
                Editor ed = doc.Editor;

                using (Transaction tr = db.TransactionManager.StartTransaction())
                {
                    try
                    {
                        // Get DataLinksManager (Must be inside main thread)
                        DataLinksManager myDlm = DataLinksManager.GetManager(db);
                        if (myDlm == null)
                        {
                            ed.WriteMessage("\nError: Unable to access Data Links Manager");
                            return;
                        }

                        // Access the active Plant 3D project using ProjectManager
                        PlantProject currentProject = PlantApplication.CurrentProject;
                        if (currentProject == null)
                        {
                            ed.WriteMessage("\nError: No active Plant 3D project found.");
                            return;
                        }

                        // Get Plant 3D file name
                        string tableName = System.IO.Path.GetFileNameWithoutExtension(db.Filename);
                        if (string.IsNullOrEmpty(tableName))
                        {
                            ed.WriteMessage("\nError: Plant 3D file name is empty, cannot create a collection.");
                            return;
                        }

                        // Initialize BSON array to hold all categories
                        var categoriesArray = new BsonArray();
                        Dictionary<string, List<BsonDocument>> categoryDict = new Dictionary<string, List<BsonDocument>>();

                        // Fetch all row IDs from Plant 3D
                        PnPRowIdArray rowIDs = myDlm.SelectAcPpRowIds(db);
                        if (rowIDs == null || rowIDs.Count == 0)
                        {
                            ed.WriteMessage("\nNo Plant 3D components found.");
                            return;

                        }

                        // Log total row IDs found
                        ed.WriteMessage($"\nTotal Row IDs Found: {rowIDs.Count}");

                        // Process Each Row
                        foreach (int rowID in rowIDs)
                        {
                            // Fetch properties for the current rowID
                            List<KeyValuePair<string, string>> properties = myDlm.GetAllProperties(rowID, true);

                            if (properties == null || properties.Count == 0)
                            {
                                ed.WriteMessage($"\nWarning: No properties found for RowID: {rowID}");
                                continue;
                            }

                            // Get the category name from "PnPClassName"
                            string category = properties.FirstOrDefault(p =>
                                p.Key.Equals("PnPClassName", StringComparison.OrdinalIgnoreCase)).Value ?? "Unknown Category";

                            // Get the element type (e.g., "ElementType")
                            string elementType = properties.FirstOrDefault(p =>
                                p.Key.Equals("ElementType", StringComparison.OrdinalIgnoreCase)).Value ?? "Unknown ElementType";

                            // Create a new BSON document for the row data
                            var rowData = new BsonDocument
                            {
                                 { "ComponentID", rowID },
                                 { "Category", category },
                                 { "ElementType", elementType }
                            };

                            // Add additional properties to rowData
                            foreach (var property in properties)
                            {
                                string key = property.Key?.Trim() ?? "UnknownProperty";
                                string value = property.Value?.Trim() ?? "N/A";
                                rowData.Add(key, value);
                            }

                            // Check if the category already exists in the dictionary
                            if (!categoryDict.ContainsKey(category))
                            {
                                categoryDict[category] = new List<BsonDocument>();
                            }

                            // Add the row data to the respective category
                            categoryDict[category].Add(rowData);
                        }

                        // Now build the final structured data with categories and versioned data
                        foreach (var categoryEntry in categoryDict)
                        {
                            // Create category document with category name and elements array (under V1)
                            var categoryDocument = new BsonDocument
                            {
                                   { "sheetName", categoryEntry.Key },
                                   { "v1", new BsonArray(categoryEntry.Value) }
                            };

                            // Add the category document to the categories array
                            categoriesArray.Add(categoryDocument);
                        }

                        // Final structured data document
                        var structured1Data = new BsonDocument
                        {
                              { "categories", categoriesArray }
                        };

                        // Log the final structured data for debugging
                        ed.WriteMessage("\nFinal Structured Data:");
                        //ed.WriteMessage(structuredData.ToJson());

                        // Check if categoriesArray is empty
                        if (categoriesArray.Count == 0)
                        {
                            ed.WriteMessage("\nError: No categories were populated.");
                            return;
                        }
;

                        tr.Commit();
                       
                        //Reference another function:
                        StoreDataToMongoDB(categoriesArray.Select(b => b.AsBsonDocument).ToList(), tableName, ed);

                        ed.WriteMessage("\nData stored successfully in MongoDB!");
                    }
                    catch (System.Exception ex)
                    {
                        ed.WriteMessage($"\nError: {ex.Message}");
                    }
                }
            }
        }

        private void StoreDataToMongoDB(List<BsonDocument> categoriesArray, string modelName, Editor ed)
        {
            try
            {
                var connectionString = "mongodb://192.168.11.109:27017/"; // Replace with actual IP
                var client = new MongoClient(connectionString);
                var database = client.GetDatabase("Plant3D");
                var collection = database.GetCollection<BsonDocument>(modelName);

                List<WriteModel<BsonDocument>> bulkOperations = new List<WriteModel<BsonDocument>>();
                ed.WriteMessage($"\nTotal categories to process: {categoriesArray.Count}");

                foreach (var categoryData in categoriesArray)
                {
                    string category = categoryData["sheetName"].AsString;
                    ed.WriteMessage($"\nProcessing category: {category}");

                    var categoryfilter = Builders<BsonDocument>.Filter.Eq("sheetName", category);
                    var existingCategory = collection.Find(categoryfilter).FirstOrDefault();

                    string newVersionKey = "v1"; // Default to v1

                    if (existingCategory != null)
                    {
                        // Get all existing version keys (v1, v2, v3...)
                        var versionKeys = existingCategory.Names
                            .Where(n => n.StartsWith("v"))
                            .Select(v => int.TryParse(v.Substring(1), out int num) ? num : 0)
                            .ToList();

                        // Find latest version number
                        int latestVersion = versionKeys.Any() ? versionKeys.Max() : 0;
                        newVersionKey = "v" + (latestVersion + 1); // Next version
                    }

                    // Extract new components from category data
                    var newComponents = categoryData.Contains("v1") ? categoryData["v1"].AsBsonArray : new BsonArray();

                    if (existingCategory != null)
                    {
                        // Add new version to existing document
                        var update = Builders<BsonDocument>.Update.Set(newVersionKey, newComponents);
                        bulkOperations.Add(new UpdateOneModel<BsonDocument>(categoryfilter, update));
                    }
                    else
                    {
                        // Insert new category with version v1
                        var newCategoryDoc = new BsonDocument
                        {
                             { "sheetName", category },
                             { newVersionKey, newComponents }
                        };
                        bulkOperations.Add(new InsertOneModel<BsonDocument>(newCategoryDoc));
                    }
                }

                if (bulkOperations.Count > 0)
                {
                    collection.BulkWrite(bulkOperations);
                    ed.WriteMessage($"\nStored {bulkOperations.Count} categories successfully.");
                }
            }
            catch (System.Exception ex)
            {
                ed.WriteMessage($"\nMongoDB Error: {ex.Message}");
            }
        }
    }
}


