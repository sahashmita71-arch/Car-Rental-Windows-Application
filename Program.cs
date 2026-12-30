using WeAreCars.Forms;

namespace WeAreCars
{
    /// <summary>
    /// Application entry point. Controls the overall screen flow:
    /// Splash screen -> Staff login -> Main window (and back to login after logout).
    /// </summary>
    static class Program
    {
        /// <summary>
        /// Starts the program. Run with the argument <c>--verify</c> to execute the automated
        /// business-logic tests in the console instead of opening the windows.
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            // Test mode: run the self-checks and exit without showing any window.
            if (args.Length > 0 && args[0].Equals("--verify", StringComparison.OrdinalIgnoreCase))
            {
                BusinessLogicVerifier.RunVerification();
                return;
            }

            ApplicationConfiguration.Initialize();

            // Safety net: if something unexpected goes wrong, show a clear message instead of crashing.
            Application.ThreadException += (sender, e) =>
            {
                MessageBox.Show(
                    "Something unexpected went wrong:\n\n" + e.Exception.Message +
                    "\n\nYour saved bookings are safe. Please try the action again.",
                    "WeAreCars - Unexpected Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };

            using var applicationContext = new WeAreCarsApplicationContext();
            Application.Run(applicationContext);
        }
    }
}
