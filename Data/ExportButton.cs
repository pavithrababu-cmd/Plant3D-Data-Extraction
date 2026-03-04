//using System;
//using System.Collections.Generic;
//using System.Security.Cryptography;
//using System.Windows.Forms;
//using Autodesk.AutoCAD.ApplicationServices;
//using Autodesk.AutoCAD.DatabaseServices;
//using Autodesk.AutoCAD.Geometry;
//using Autodesk.AutoCAD.EditorInput;
//using Autodesk.AutoCAD.Runtime;
//using Autodesk.ProcessPower.PlantInstance;
//using Autodesk.ProcessPower.PnP3dObjects;
//using Autodesk.ProcessPower.ProjectManager;
//using Autodesk.ProcessPower.DataLinks;
//using Autodesk.ProcessPower.DataObjects;
//using MongoDB.Bson;
//using MongoDB.Driver;

//namespace Data
//{
//    public partial class DataManagerPlugin
//    {
//        [CommandMethod("ExportPlant3DData")]
//        public void ExportButton_Click()
//        {
//            try
//            {
//                // Get Active AutoCAD Document
//                Document doc = Autodesk.AutoCAD.ApplicationServices.Application.DocumentManager.MdiActiveDocument;
//                Database db = doc.Database;
//                Editor ed = doc.Editor;

//                // Lists for storing Plant 3D data
//                List<BsonDocument> componentList = new List<BsonDocument>();

//                // Get the active Plant 3D project
//                PlantProject currentProject = PlantApplication.CurrentProject;
//                if (currentProject == null)
//                {
//                    MessageBox.Show("No active Plant 3D project found!");
//                    return;
//                }

//                // Get the Plant 3D Project Manager
//                ProjectManager projectManager = PlantApplication.CurrentProject;

//                // Get the P&ID Database
//                Project prj = PnPProjectUtils.GetProjectPartForCurrentDocument();
//                DataLinksManager dlm = prj.DataLinksManager;
//                PnPDatabase pnpDb = dlm.GetPnPDatabase();

//                using (Transaction tr = db.TransactionManager.StartTransaction())
//                {
//                    BlockTable blockTable = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);

//                    foreach (Autodesk.AutoCAD.DatabaseServices.ObjectId blockId in blockTable)
//                    {
//                        BlockTableRecord blockRecord = (BlockTableRecord)tr.GetObject(blockId, OpenMode.ForRead);
//                        foreach (Autodesk.AutoCAD.DatabaseServices.ObjectId entityId in blockRecord)
//                        {
//                            Entity entity = (Entity)tr.GetObject(entityId, OpenMode.ForRead);
//                            if (entity == null) continue;

//                            // Create a BsonDocument to store component data
//                            BsonDocument componentData = new BsonDocument
//                            {
//                                { "EntityType", entity.GetType().Name },
//                                { "Handle", entity.Handle.ToString() }
//                            };

//                            // Get Plant 3D component data

//                            PnPComponent component = PnPComponent.GetComponent(entityId);
//                            if (component != null)
//                            {
//                                // Get and add component properties
//                                foreach (PnPProperty prop in component.GetAllProperties())
//                                {
//                                    if (prop != null && prop.Value != null)
//                                    {

//                                        componentData.Add(prop.DisplayName, prop.Value.ToString());
//                                    }
//                                }
//                            }

//                            componentList.Add(componentData);
//                        }
//                    }
//                    tr.Commit();
//                }

//                // Export to MongoDB
//                InsertDataIntoMongoDB(componentList);

//                MessageBox.Show("Exported Successfully to MongoDB!");
//            }
//            catch (System.Exception ex)
//            {
//                MessageBox.Show($"Error: {ex.Message}");
//            }
//        }

//        //MongoDB Insertion
//        private void InsertDataIntoMongoDB(List<BsonDocument> componentList)
//        {
//            try
//            {
//                var client = new MongoClient("your_mongo_connection_string");
//                var database = client.GetDatabase("Plant3DData");
//                var collection = database.GetCollection<BsonDocument>("Components");

//                collection.InsertMany(componentList);
//            }
//            catch (System.Exception ex)
//            {
//                MessageBox.Show($"MongoDB Error: {ex.Message}");
//            }
//        }
//    }
//}
