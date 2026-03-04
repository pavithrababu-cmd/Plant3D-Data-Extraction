using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Runtime;
using Autodesk.Windows;
using System.Windows.Input;

[assembly: CommandClass(typeof(Plant3DCustomButton.MyApp))]

namespace Plant3DCustomButton
{
    // Main Application Class implementing IExtensionApplication
    public class MyApp : IExtensionApplication
    {
        // Initialize the application by adding the ribbon button
        public void Initialize()
        {
            CreateRibbonButton();
        }

        // Terminate the application (cleanup if necessary)
        public void Terminate()
        {
            // Clean-up logic if needed
        }

        // Method to create the ribbon button
        private void CreateRibbonButton()
        {
            // Access the RibbonControl (where buttons are added)
            RibbonControl ribbonControl = ComponentManager.Ribbon;

            // Create a custom ribbon tab
            RibbonTab ribbonTab = null;

            if (ribbonTab == null)
            {
                ribbonTab = new RibbonTab { Title = "My Custom Tab", Id = "MyCustomTab" };
                ribbonControl.Tabs.Add(ribbonTab);
            }

            // Create a ribbon panel
            RibbonPanelSource panelSource = new RibbonPanelSource { Title = "My Custom Panel" };
            RibbonPanel ribbonPanel = new RibbonPanel { Source = panelSource };
            ribbonTab.Panels.Add(ribbonPanel);

            // Create the ribbon button
            RibbonButton button = new RibbonButton
            {
                Text = "Open Form",
                CommandHandler = new OpenFormCommandHandler()  // The command handler to open the form
            };

            panelSource.Items.Add(button);
        }
    }
}