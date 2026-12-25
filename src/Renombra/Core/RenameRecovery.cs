using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace Renombra.Core;

// One immutable plan per user. Location is inferred from file identity after
// every restart, including a stop between a rename and the next instruction.
public static class RenameRecovery
{
    internal sealed record Entry(string Source, string Temporary, string Destination, FileStamp Stamp,
        ulong? PreviousCreation = null, string? Digest = null, ulong? IncomingCreation = null)
    {
        // The last occupant of Source during rollback is the incoming edge,
        // not the old occupant of Destination on the outgoing edge.
        internal ulong? InheritedAt(string path) =>
            StringComparer.OrdinalIgnoreCase.Equals(path, Source) ? IncomingCreation :
            StringComparer.OrdinalIgnoreCase.Equals(path, Destination) ||
            StringComparer.OrdinalIgnoreCase.Equals(path, Temporary) ? PreviousCreation : null;
    }

    internal static Entry Plan(RenameMove move, Dictionary<string, FileStamp> sources, Dictionary<string, FileStamp> incoming)
    {
        var stamp = sources[move.Source];
        var entry = new Entry(move.Source, Path.Combine(Path.GetDirectoryName(move.Source)!,
            $".renombra-{Guid.NewGuid():N}.tmp"), move.Destination, stamp);
        ulong? prior = sources.TryGetValue(move.Destination, out var previous) && previous != stamp ? previous.Created : null;
        ulong? next = incoming.TryGetValue(move.Source, out var occupant) && occupant != stamp ? occupant.Created : null;
        if (prior == null && next == null) return entry;
        // NTFS can transfer the previous occupant's creation time to a reused name.
        using var file = File.OpenRead(move.Source);
        if (FileStamp.Read(file.SafeFileHandle, move.Source) != stamp)
            throw new IOException($"Cambió el origen «{move.Source}».");
        return entry with { PreviousCreation = prior, IncomingCreation = next, Digest = Convert.ToHexString(SHA256.HashData(file)) };
    }
    private sealed record Journal(int Version, Entry[] Entries);
    internal static string Folder { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RaspOdex", "Recovery");
    public static string JournalPath => Path.Combine(Folder, "pending.v1");
    internal static event Action<string>? Moved;

    internal static FileStream Acquire()
    {
        Directory.CreateDirectory(Folder);
        try
        {
            return new FileStream(Path.Combine(Folder, "lock"), FileMode.OpenOrCreate,
                FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException ex)
        {
            throw new IOException("No se pudo bloquear el registro. Comprueba si hay otra operación de RaspOdex en curso.", ex);
        }
    }

    public static bool Pending
    {
        get
        {
            try { File.GetAttributes(JournalPath); return true; }
            catch (FileNotFoundException) { return false; }
            catch (DirectoryNotFoundException) { return false; }
        }
    }

    internal static void Begin(Entry[] entries)
    {
        if (Pending) throw new IOException("Hay un lote pendiente. Vuelve a abrir RaspOdex para recuperarlo antes de continuar.");
        if (entries.Any(e => e.Stamp.FileId == 0) ||
            entries.DistinctBy(e => (e.Stamp.Volume, e.Stamp.FileId)).Count() != entries.Length)
            throw new IOException("No se puede identificar de forma inequívoca cada archivo del lote.");
        var payload = ProtectedData.Protect(JsonSerializer.SerializeToUtf8Bytes(new Journal(1, entries)),
            null, DataProtectionScope.CurrentUser);
        var draft = JournalPath + "." + Guid.NewGuid().ToString("N");
        using (var stream = new FileStream(draft, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            stream.Write(payload);
            stream.Flush(true);
        }
        File.Move(draft, JournalPath, false);
    }

    internal static void Move(Entry e, string from, string to, string phase)
    {
        FileStamp.RenameVerified(from, to, e, phase);
        Moved?.Invoke(phase);
    }

    public static int Recover()
    {
        using var guard = Acquire();
        if (!Pending) return 0;
        Journal? plan;
        try
        {
            var bytes = ProtectedData.Unprotect(File.ReadAllBytes(JournalPath), null, DataProtectionScope.CurrentUser);
            plan = JsonSerializer.Deserialize<Journal>(bytes);
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException)
        {
            throw new IOException($"No se pudo validar el registro «{JournalPath}». Se conserva para revisión.", ex);
        }
        if (plan is not { Version: 1, Entries.Length: > 0 })
            throw new IOException("Registro de recuperación desconocido. No se moverán archivos.");
        Restore(plan.Entries);
        return plan.Entries.Length;
    }

    internal static void Restore(Entry[] entries)
    {
        // Preflight the entire graph, including swaps. Never guess based on a
        // temporary name alone and never move a conflicting directory entry.
        var comparer = StringComparer.OrdinalIgnoreCase;
        var found = new Dictionary<FileStamp, string>();
        var byId = entries.ToDictionary(e => (e.Stamp.Volume, e.Stamp.FileId));
        var paths = entries.SelectMany(e => new[] { e.Source, e.Temporary, e.Destination }).Distinct(comparer);
        foreach (var path in paths)
        {
            try { File.GetAttributes(path); }
            catch (FileNotFoundException) { continue; }
            var stamp = FileStamp.Capture(path);
            if (byId.TryGetValue((stamp.Volume, stamp.FileId), out var owner) && owner.Digest != null)
            {
                using var file = File.OpenRead(path);
                FileStamp.CheckCycle(file.SafeFileHandle, path, owner);
                stamp = owner.Stamp;
            }
            if (!found.TryAdd(stamp, path))
                throw new IOException($"Identidad ambigua en «{path}» y «{found[stamp]}». No se sobrescribió ningún archivo.");
        }

        var current = new Dictionary<Entry, string>();
        foreach (var e in entries)
        {
            if (!found.TryGetValue(e.Stamp, out var path) ||
                !(comparer.Equals(path, e.Source) || comparer.Equals(path, e.Temporary) || comparer.Equals(path, e.Destination)))
                throw new IOException($"Falta el original o cambió su identidad o contenido. Revisa «{e.Source}», «{e.Temporary}» y «{e.Destination}».");
            if (comparer.Equals(path, e.Source) &&
                (path != e.Source || comparer.Equals(e.Source, e.Destination)))
                path = Directory.EnumerateFiles(Path.GetDirectoryName(path)!, Path.GetFileName(path))
                    .Single(p => comparer.Equals(p, path));
            current.Add(e, path);
        }
        var owned = entries.Select(e => e.Stamp).ToHashSet();
        foreach (var pair in found)
            if (!owned.Contains(pair.Key))
                throw new IOException($"Conflicto en «{pair.Value}». Hay otro archivo en esa ruta. Conserva ambos y deja libre la ruta antes de reintentar.");

        foreach (var (e, path) in current)
            if (path != e.Source && !comparer.Equals(path, e.Temporary))
                Move(e, path, e.Temporary, "recover-stage");
        foreach (var (e, path) in current)
            if (path != e.Source)
                Move(e, e.Temporary, e.Source, "recover-original");
        // An earlier recovery may have stopped between rename and SetFileTime.
        foreach (var (e, path) in current)
            if (path == e.Source && e.Digest != null && FileStamp.Capture(path) != e.Stamp)
                FileStamp.RenameVerified(path, path, e, "recover-time");
        Verify(entries, true);
        File.Delete(JournalPath);
    }

    internal static void Verify(Entry[] entries, bool original)
    {
        foreach (var e in entries)
        {
            var path = original ? e.Source : e.Destination;
            if (FileStamp.Capture(path) != e.Stamp)
                throw new IOException($"No se pudo verificar «{path}». Se conserva el registro de recuperación.");
        }
    }
}
