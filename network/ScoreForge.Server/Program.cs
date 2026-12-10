namespace ScoreForge.Server;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        // Last-resort safety net: background failures are logged/shown instead of crashing the server.
        Application.ThreadException += (_, e) => MessageBox.Show(e.Exception.Message, "Live Hub server", MessageBoxButtons.OK, MessageBoxIcon.Error);
        Application.Run(new ServerForm());
    }
}
