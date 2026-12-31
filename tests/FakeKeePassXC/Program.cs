using System;
using System.IO;
using System.Windows.Forms;

// No argument: a window whose title follows title.txt.
// With --lock: logs the call and sets the title to locked, unless refuse.txt exists.
internal static class Program
{
    private static string Local(string name) => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, name);

    private static void Main(string[] args)
    {
        if (args.Length > 0)
        {
            File.AppendAllText(Local("calls.log"), string.Join(" ", args) + Environment.NewLine);
            if (!File.Exists(Local("refuse.txt"))) File.WriteAllText(Local("title.txt"), "database [Locked] - KeePassXC");
            return;
        }
        var form = new Form { Text = "database - KeePassXC" };
        var timer = new Timer { Interval = 100, Enabled = true };
        timer.Tick += (s, e) =>
        {
            try { form.Text = File.ReadAllText(Local("title.txt")).Trim(); }
            catch (IOException) { }
        };
        Application.Run(form);
    }
}
