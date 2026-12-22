using System.Security.Cryptography;

namespace VerticalDistrict.Core.Persistence;

/// <summary>Verified reads and flushed, same-volume publication of exact encoded bytes.</summary>
internal static class SaveFiles
{
    internal static byte[] Read(string path) => Read(path, out _, inspect: false);

    internal static byte[] Read(string path, out string? revision, bool inspect = true)
    {
        revision = null;
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        var size = stream.Length;
        // The JSON codec takes a contiguous byte array. Only the runtime's
        // addressable array length constrains the file, with no game size cap.
        if (size > Array.MaxLength)
        {
            // Even a broken file must be identifiable before the player may delete it.
            if (inspect) revision = Convert.ToHexString(SHA256.HashData(stream));
            throw new SaveValidationException("This file is too large for the runtime to read into memory.");
        }
        var bytes = new byte[size];
        stream.ReadExactly(bytes);
        if (stream.ReadByte() != -1) throw new SaveValidationException("The selected save changed. Refresh and retry.");
        if (inspect) revision = PortableSave.Hash(bytes);
        return bytes;
    }

    internal static string Revision(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    private static void RequireRevision(string path, string? expected)
    {
        string? revision;
        try { revision = Revision(path); }
        catch (FileNotFoundException) { revision = null; }
        if (revision != expected) throw new SaveValidationException("The selected save changed. Refresh and retry.");
    }

    internal static void RequireBackup(string target, SaveEntry entry)
    {
        if (entry.HasBackup != (entry.BackupRevision != null))
            throw new SaveValidationException("Unable to verify the backup. Check folder access and refresh.");
        RequireRevision(target + ".prev", entry.BackupRevision);
    }

    // Keep byte-for-byte verification without allocating a second save-sized array.
    private static bool Matches(string path, ReadOnlySpan<byte> expected)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (stream.Length != expected.Length) return false;
        Span<byte> buffer = stackalloc byte[16 * 1024];
        while (!expected.IsEmpty)
        {
            var chunk = buffer[..Math.Min(buffer.Length, expected.Length)];
            stream.ReadExactly(chunk);
            if (!chunk.SequenceEqual(expected[..chunk.Length])) return false;
            expected = expected[chunk.Length..];
        }
        return stream.ReadByte() == -1;
    }

    internal static void Publish(string target, byte[] bytes, string? expectedRevision, bool rotateBackup = true)
    {
        var temporary = Path.Combine(Path.GetDirectoryName(target)!, $".{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                       4096, FileOptions.WriteThrough))
            {
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }
            if (!Matches(temporary, bytes))
                throw new IOException("Temporary save verification failed.");
            if (expectedRevision == null)
            {
                // New slots and exports must never replace a file, even one that
                // appeared between the file picker closing and the end of the write.
                File.Move(temporary, target);
                return;
            }
            RequireRevision(target, expectedRevision);
            File.Replace(temporary, target, rotateBackup ? target + ".prev" : null);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }

    internal static void Delete(string target, SaveEntry entry)
    {
        if (entry.HasPrimary != (entry.Revision != null))
            throw new SaveValidationException("Unable to verify the selected files. Check folder access and refresh.");
        RequireRevision(target, entry.Revision);
        RequireBackup(target, entry);
        // Check and move both generations before discarding either. A locked backup
        // must not cause the primary to disappear when deletion fails.
        var staged = new List<(string Source, string Temporary)>();
        void Stage(string source)
        {
            if (File.GetAttributes(source).HasFlag(FileAttributes.ReadOnly)) throw new UnauthorizedAccessException();
            var temporary = source + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.Move(source, temporary);
            staged.Add((source, temporary));
        }
        try
        {
            if (entry.HasPrimary) Stage(target);
            if (entry.HasBackup) Stage(target + ".prev");
            foreach (var file in staged) File.Delete(file.Temporary);
        }
        catch
        {
            foreach (var file in staged)
                if (File.Exists(file.Temporary)) File.Move(file.Temporary, file.Source);
            throw;
        }
    }
}
