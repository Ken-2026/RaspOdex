using System.IO;
using System.Reflection;
using Renombra.Core;

static class RecoveryTest
{
    internal static void Run(string root, string[] args)
    {
        if (!Guid.TryParseExact(args[1], "N", out var id)) throw new ArgumentException();
        var dir = Path.Combine(root, "recovery", id.ToString("N"));
        var journal = Path.Combine(dir, "journal");
        var type = typeof(RenameRecovery);
        type.GetProperty("Folder", BindingFlags.Static | BindingFlags.NonPublic)!.SetValue(null, journal);
        if (RenameRecovery.JournalPath != Path.Combine(journal,"pending.v1")) throw new Exception("Isolation failed");
        int left = 2;
        Action<string> stop = phase => {
            if (args.Length > 3 && phase == args[3] && --left == 0)
            {
                if (!RenameRecovery.Pending) throw new Exception("Missing journal");
                Console.WriteLine($"Interrupted at {phase}");
                Console.Out.Flush();
                Environment.Exit(73);
            }
        };
        void Arm() => type.GetEvent("Moved", BindingFlags.Static | BindingFlags.NonPublic)!
            .GetAddMethod(true)!.Invoke(null, [stop]);
        Console.WriteLine($"{args[2]} pending={RenameRecovery.Pending}");
        try
        {
            if (args[2] == "recover")
            {
                Arm();
                Console.WriteLine($"Verified {RenameRecovery.Recover()} pending={RenameRecovery.Pending}");
                return;
            }
            var paths = Enumerable.Range(0, 8).Select(i => Path.Combine(dir,$"item{i}.txt")).ToArray();
            if (args[2] == "blocked") paths = [Path.Combine(dir,"probe.txt")];
            var items = paths.Select(p => new FileItem(p,File.GetLastWriteTime(p),File.GetCreationTime(p))).ToArray();
            var rows = RenameEngine.Preview(items, new RenameOptions(Template:"new_{nombre}")).ToArray();
            if (args[2] == "cycle")
                for (int i=0;i<rows.Length;i++) rows[i]=rows[i] with { NewName=Path.GetFileName(paths[(i+1)%paths.Length]) };
            if (args[2] == "case")
                for (int i=0;i<rows.Length;i++) rows[i]=rows[i] with { NewName=Path.GetFileName(paths[i]).ToUpperInvariant() };
            if (args[2] == "locked")
            {
                using var locked = File.OpenRead(paths[4]);
                RenameEngine.Apply(rows);
                throw new Exception("Lock ignored");
            }
            if (args[2] == "undo")
            {
                var moves=RenameEngine.Apply(rows);
                Arm();
                RenameEngine.Undo(moves);
            }
            else
            {
                Arm();
                RenameEngine.Apply(rows);
            }
        }
        catch (IOException ex)
        {
            Console.WriteLine($"Refused: {ex.Message}");
            Environment.ExitCode=42;
        }
    }
}
