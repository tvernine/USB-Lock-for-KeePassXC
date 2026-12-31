using System;
using System.IO;
using System.Windows.Forms;

// Sans argument : une fenêtre dont le titre suit le fichier titre.txt.
// Avec --lock : note l'appel et passe le titre à « verrouillée », sauf si refuse.txt existe.
internal static class Program
{
    private static string Local(string name) => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, name);

    private static void Main(string[] args)
    {
        if (args.Length > 0)
        {
            File.AppendAllText(Local("appels.log"), string.Join(" ", args) + Environment.NewLine);
            if (!File.Exists(Local("refuse.txt"))) File.WriteAllText(Local("titre.txt"), "base [verrouillée] - KeePassXC");
            return;
        }
        var form = new Form { Text = "base - KeePassXC" };
        var timer = new Timer { Interval = 100, Enabled = true };
        timer.Tick += (s, e) =>
        {
            try { form.Text = File.ReadAllText(Local("titre.txt")).Trim(); }
            catch (IOException) { }
        };
        Application.Run(form);
    }
}
