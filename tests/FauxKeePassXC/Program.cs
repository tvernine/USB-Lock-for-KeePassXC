using System;
using System.IO;
using System.Threading;

internal static class Program
{
    private static void Main(string[] args)
    {
        if (args.Length == 0) Thread.Sleep(Timeout.Infinite);
        File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appels.log"),
            DateTime.Now.ToString("HH:mm:ss.fff ") + string.Join(" ", args) + Environment.NewLine);
    }
}
