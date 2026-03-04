using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Runtime;
using Autodesk.AutoCAD.DatabaseServices;

[assembly: CommandClass(typeof(compare.VersionComparison))]

namespace compare
{
    public class VersionComparison
    {
        private static Dictionary<int, Dictionary<string, string>> version1Data = new Dictionary<int, Dictionary<string, string>>();
        private static Dictionary<int, Dictionary<string, string>> version2Data = new Dictionary<int, Dictionary<string, string>>();

        [CommandMethod("COMPARE_MODEL_VERSIONS")]
        public static void CompareModelVersions()
        {


            Document doc = Application.DocumentManager.MdiActiveDocument;
            if (doc == null) return;

            Editor ed = doc.Editor;
            Database db = doc.Database;

            ed.WriteMessage("\nCapturing Version 1 (Initial State)...");

            // Step 1: Capture Version 1 Data
            version1Data = CaptureModelData(doc);
            if (version1Data.Count == 0)
            {
                ed.WriteMessage("\nNo data captured for Version 1. Exiting.");
                return;
            }

            ed.WriteMessage("\nVersion 1 saved. Modify the model and press ENTER to capture Version 2...");

            // Step 2: Wait for user modification
            PromptStringOptions options = new PromptStringOptions("\nPress ENTER after modifying the model...");
            options.AllowSpaces = true;
            ed.GetString(options);

            ed.WriteMessage("\nCapturing Version 2 (After Modifications)...");

            // Step 3: Capture Version 2 Data
            version2Data = CaptureModelData(doc);
            if (version2Data.Count == 0)
            {
                ed.WriteMessage("\nNo data captured for Version 2. Exiting.");
                return;
            }

            // Step 4: Compare Versions
            ed.WriteMessage("\nComparing Versions...");
            List<string> changes = CompareVersions();

            // Step 5: Display Results in Command Line
            if (changes.Count > 0)
            {
                ed.WriteMessage("\nModel Comparison Results:\n" + string.Join("\n", changes));
            }
            else
            {
                ed.WriteMessage("\nNo differences found between Version 1 and Version 2.");
            }
        }

        private static Dictionary<int, Dictionary<string, string>> CaptureModelData(Document doc)
        {
            Editor ed = doc.Editor;
            Dictionary<int, Dictionary<string, string>> capturedData = new Dictionary<int, Dictionary<string, string>>();

            // Dummy Example Data - Replace with real model data retrieval
            Random rand = new Random();
            for (int i = 1; i <= 5; i++)
            {
                capturedData[i] = new Dictionary<string, string>
            {
                { "ComponentType", "Pipe" },
                { "Diameter", (rand.Next(100, 500)).ToString() },
                { "Material", "Steel" }
            };
            }

            return capturedData;
        }

        private static List<string> CompareVersions()
        {
            List<string> changes = new List<string>();

            HashSet<int> version1RowIDs = new HashSet<int>(version1Data.Keys);
            HashSet<int> version2RowIDs = new HashSet<int>(version2Data.Keys);

            // Find Added Components
            foreach (var rowID in version2RowIDs.Except(version1RowIDs))
            {
                changes.Add($"New Component Added: ID {rowID}");
            }

            // Find Modified Components
            foreach (var rowID in version2RowIDs.Intersect(version1RowIDs))
            {
                foreach (var prop in version2Data[rowID])
                {
                    string oldValue = version1Data[rowID].ContainsKey(prop.Key) ? version1Data[rowID][prop.Key] : "N/A";
                    if (oldValue != prop.Value)
                    {
                        changes.Add($"Component {rowID} - {prop.Key} changed: {oldValue} -> {prop.Value}");
                    }
                }
            }

            // Find Removed Components
            foreach (var rowID in version1RowIDs.Except(version2RowIDs))
            {
                changes.Add($"Component Removed: ID {rowID}");
            }

            return changes;
        }
    }
}