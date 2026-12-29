namespace PasswordReminder;

internal static class Program
{
    /// <summary>Usage: PasswordReminder [--state-dir PATH] (another folder, to test with a fake passphrase).</summary>
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        string directory = args is ["--state-dir", var path] ? Path.GetFullPath(path) : StateStore.DefaultDirectory;

        using var mutex = new Mutex(initiallyOwned: true, @"Local\PasswordReminder", out bool isFirst);
        if (!isFirst)
        {
            MessageBox.Show("PasswordReminder tourne déjà : regarde dans la zone de notification.", "PasswordReminder");
            return;
        }

        Application.Run(new TrayApp(new StateStore(directory)));
    }
}
