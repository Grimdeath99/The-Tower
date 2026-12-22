using System.Security.Cryptography;

namespace VerticalDistrict.Core.Persistence;

/// <summary>Bounded reads and flushed, same-volume publication of exact encoded bytes.</summary>
internal static class SaveFiles
{
    internal static byte[] Read(string path) => Read(path, out _, inspect: false);

    internal static byte[] Read(string path, out string? revision, bool inspect = true)
    {
        revision = null;
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        var size = stream.Length;
        if (size > PortableSave.Limit)
        {
            // Even a broken file must be identifiable before the player may delete it.
            if (inspect) revision = Convert.ToHexString(SHA256.HashData(stream));
            throw new SaveValidationException("This save exceeds the 64 MiB limit.");
        }
        var bytes = new byte[size];
        stream.ReadExactly(bytes);
        if (stream.ReadByte() != -1) throw new SaveValidationException("The selected save changed. Refresh and retry.");
        if (inspect) revision = PortableSave.Hash(bytes);
        return bytes;
    }

    private static void RequireRevision(string path, string? expected)
    {
        string? revision;
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            revision = Convert.ToHexString(SHA256.HashData(stream));
        }
        catch (FileNotFoundException) { revision = null; }
        if (revision != expected) throw new SaveValidationException("The selected save changed. Refresh and retry.");
    }

    internal static void RequireBackup(string target, SaveEntry entry)
    {
        if (entry.HasBackup != (entry.BackupRevision != null))
            throw new SaveValidationException("Unable to verify the backup. Check folder access and refresh.");
        RequireRevision(target + ".prev", entry.BackupRevision);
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
            if (!Read(temporary).AsSpan().SequenceEqual(bytes))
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
