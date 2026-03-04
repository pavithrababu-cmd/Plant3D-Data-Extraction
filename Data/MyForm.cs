using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.ProcessPower.PnP3dObjects;
using Autodesk.ProcessPower.DataLinks;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Windows.Forms;


namespace Plant3DCustomButton
{
    // Form class containing Export and Import buttons
    public partial class MyForm : Form
    {
        public MyForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.ExportButton = new System.Windows.Forms.Button();
            this.ImportButton = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // ExportButton
            // 
            this.ExportButton.Location = new System.Drawing.Point(20, 20);
            this.ExportButton.Name = "ExportButton";
            this.ExportButton.Size = new System.Drawing.Size(100, 30);
            this.ExportButton.TabIndex = 0;
            this.ExportButton.Text = "Export";  
            this.ExportButton.Click += new System.EventHandler(this.ExportButton_Click);
            // 
            // ImportButton
            // 
            this.ImportButton.Location = new System.Drawing.Point(20, 70);
            this.ImportButton.Name = "ImportButton";
            this.ImportButton.Size = new System.Drawing.Size(100, 30);
            this.ImportButton.TabIndex = 1;
            this.ImportButton.Text = "OK";
            this.ImportButton.Click += new System.EventHandler(this.ImportButton_Click);
            // 
            // MyForm
            // 
            this.ClientSize = new System.Drawing.Size(200, 120);
            this.Controls.Add(this.ExportButton);
            this.Controls.Add(this.ImportButton);
            this.Name = "MyForm";
            this.Text = "Import/Export Form";
            this.ResumeLayout(false);

        }

        private System.Windows.Forms.Button ExportButton;
        private System.Windows.Forms.Button ImportButton;

        // Event handler for the Export button
        private void ExportButton_Click(object sender, EventArgs e)
        {
            try
            {
                // Connect to AutoCAD Document
                Document doc = Autodesk.AutoCAD.ApplicationServices.Application.DocumentManager.MdiActiveDocument;
                Database db = doc.Database;
                Editor ed = doc.Editor;

                //ProjectionDefinition
                List<string> elementData = new List<string>();
                List<BsonDocument> componentList = new List<BsonDocument>();

                using (Transaction tr = db.TransactionManager.StartTransaction())
                {
                    BlockTable blockTable = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);

                    foreach (Autodesk.AutoCAD.DatabaseServices.ObjectId blockId in blockTable)
                    {
                        BlockTableRecord blockRecord = (BlockTableRecord)tr.GetObject(blockId, OpenMode.ForRead);
                        foreach (Autodesk.AutoCAD.DatabaseServices.ObjectId entityId in blockRecord)
                        {
                            Entity entity = (Entity)tr.GetObject(entityId, OpenMode.ForRead);
                            MessageBox.Show($"Entity :{entity.GetType().Name}\nHandle: {entity.Handle.ToString()}");

                            // Create a BsonDocument to store dynamic properties
                            BsonDocument componentData = new BsonDocument();

                            // Add all AutoCAD properties dynamically using reflection
                            foreach (var property in entity.GetType().GetProperties())
                            {
                                try
                                {
                                    object value = property.GetValue(entity); // Get property value
                                    if (value != null)
                                    {
                                        componentData.Add(property.Name, value.ToString());
                                    }
                                }
                                catch (Exception ex)
                                {
                                    // Ignore properties that throw exceptions
                                    Console.WriteLine($"Error fetching {property.Name}: {ex.Message}");
                                }
                            }


                            componentList.Add(componentData);
                        }
                    }

                    tr.Commit();
                }
                // Send Data to MongoDB Cloud
                InsertDataIntoMongoDB(componentList);

                MessageBox.Show("Exported Successfully to MongoDB!");
            }
            catch (System.Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}");
            }
        }
            private void InsertDataIntoMongoDB(List<BsonDocument> componentList)
            {
                try
                {
                    // MongoDB Connection String (Change this to your actual MongoDB connection)
                    string connectionString = "mongodb+srv://Pavithra:Usam%402024@cluster.dpv6z.mongodb.net/?retryWrites=true&w=majority&appName=Cluster";
                    var client = new MongoClient(connectionString);
                    var database = client.GetDatabase(" Sample");
                    MessageBox.Show("Database connected successfully");
                    var collection = database.GetCollection<BsonDocument>("Plant3D");

                    // Insert Data
                    collection.InsertMany(componentList);
                }
                catch (System.Exception ex)
                {
                    MessageBox.Show($"MongoDB Error: {ex.Message}");
                }
            }

            // Event handler for the Import button
            private void ImportButton_Click(object sender, EventArgs e)
            {
                   MessageBox.Show("Import functionality  not implemented yet.");
            }
    }
}