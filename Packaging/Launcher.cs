using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Reflection;
[assembly: AssemblyTitle("VOID Media")]
[assembly: AssemblyVersion("1.0.0.0")]
internal static class Launcher
{
    // Windows command-line escaping preserves spaces, quotes and trailing slashes.
    private static string Quote(string value)
    {
        var result = new StringBuilder("\"");
        int slashes = 0;
        foreach (char c in value) {
            if (c == '\\') { slashes++; continue; }
            if (c == '"') { result.Append('\\', slashes * 2 + 1); result.Append(c); }
            else { result.Append('\\', slashes); result.Append(c); }
            slashes = 0;
        }
        result.Append('\\', slashes * 2); result.Append('"');
        return result.ToString();
    }
    [STAThread]
    private static int Main(string[] args)
    {
        string app = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "App", "VOID.Audio.exe");
        try {
            if (!File.Exists(app)) throw new FileNotFoundException("Keep the App folder beside VOID.Audio.exe, or reinstall VOID Media.");
            var arguments = new StringBuilder();
            foreach (string arg in args) { if (arguments.Length > 0) arguments.Append(' '); arguments.Append(Quote(arg)); }
            using (Process process = Process.Start(new ProcessStartInfo(app, arguments.ToString()) { WorkingDirectory = Path.GetDirectoryName(app), UseShellExecute = false })) { }
            return 0;
        } catch (Exception error) {
            MessageBox.Show(error.Message, "VOID Media", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }
}
