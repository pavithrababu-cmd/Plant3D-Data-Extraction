using System;
using System.Windows.Forms;
using System.Windows.Input;

namespace Plant3DCustomButton
{
    // Command handler to open the form when the button is clicked
    public class OpenFormCommandHandler : ICommand
    {
        // Event for CanExecuteChanged (not used in this example)
        public event EventHandler CanExecuteChanged;

        // Determines if the command can be executed (always true here)
        public bool CanExecute(object parameter)
        {
            return true;  // Always allow the button to be clicked
        }

        // Executes the command to open the form
        public void Execute(object parameter)
        {
            // Create and show the form
            MyForm form = new MyForm();
            form.ShowDialog();
        }
    }
}