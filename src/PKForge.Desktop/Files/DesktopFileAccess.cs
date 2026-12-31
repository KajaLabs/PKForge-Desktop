using PKForge.Domain;
using PKForge.Infrastructure;

namespace PKForge.App;

/// <summary>Reads and writes saves where they are: a document's id is its full path.</summary>
public sealed class DesktopFileAccess : ISaveFileAccess
{
    /// <summary>Opens a file another program may have open too.</summary>
    internal static FileStream OpenShared(string path) =>
        new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    public async ValueTask<ReadOnlyMemory<byte>> ReadAsync(string documentId, CancellationToken cancellationToken = default)
    {
        await using var input = OpenShared(documentId);
        using var buffer = new MemoryStream();
        await input.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
        return buffer.ToArray();
    }

    public ValueTask WriteAtomicallyAsync(string documentId, ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken = default) =>
        new(Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            Replace(documentId, bytes.Span);
        }, CancellationToken.None));

    /// <summary>
    /// The bytes are complete on the disk under another name before they take the save's place: a crash or
    /// a power cut leaves the old save or the new one. A link stays a link, and the file keeps its rights.
    /// </summary>
    internal static void Replace(string path, ReadOnlySpan<byte> bytes)
    {
        path = File.ResolveLinkTarget(path, returnFinalTarget: true)?.FullName ?? Path.GetFullPath(path);
        if (!File.Exists(path)) throw new FileNotFoundException("The save is not there any more.", path);
        var info = new FileInfo(path);
        if (info.IsReadOnly) throw new UnauthorizedAccessException("The save is read-only.");
        var temporary = Path.Combine(info.DirectoryName!, $".{info.Name}.{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }
            if (OperatingSystem.IsWindows())
            {
                // Some synced, network and USB drives can't swap two files. A save another program holds refuses both ways, and stays as it was.
                try { File.Replace(temporary, path, null, ignoreMetadataErrors: true); }
                catch (IOException) when (File.Exists(temporary)) { File.Move(temporary, path, overwrite: true); }
            }
            else
            {
                File.SetUnixFileMode(temporary, File.GetUnixFileMode(path));
                File.Move(temporary, path, overwrite: true);
            }
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }

    /// <summary>
    /// On Windows an emulator that has the game running usually holds its save open, and would write its
    /// own copy over the edit. macOS and Linux don't tell.
    /// </summary>
    public ValueTask<string?> WhyWriteIsUnsafeAsync(string documentId, CancellationToken cancellationToken = default)
    {
        if (!OperatingSystem.IsWindows() || !File.Exists(documentId)) return new((string?)null);
        try
        {
            using var alone = new FileStream(documentId, FileMode.Open, FileAccess.Read, FileShare.None);
            return new((string?)null);
        }
        catch (IOException)
        {
            return new("Another program has this save open. Close the game there, then open this save again.");
        }
        catch (UnauthorizedAccessException) { return new((string?)null); } // said by the write itself
    }
}

/// <summary>The files of a folder the player chose, by path.</summary>
public sealed class DesktopFolderAccess : IFolderFileAccess, IFolderTreeAccess
{
    public ValueTask<IReadOnlyList<PickedDocument>> ListFilesAsync(string treeId, CancellationToken cancellationToken = default) =>
        new(Task.Run<IReadOnlyList<PickedDocument>>(() =>
            [.. new DirectoryInfo(treeId).EnumerateFiles().Where(IsTheirs).Select(file => new PickedDocument(file.FullName, file.Name))], cancellationToken));

    public async ValueTask<ReadOnlyMemory<byte>> ReadFileAsync(string documentId, CancellationToken cancellationToken = default) =>
        await File.ReadAllBytesAsync(documentId, cancellationToken).ConfigureAwait(false);

    public async ValueTask WriteFileAsync(string treeId, string fileName, ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(treeId)) throw new DirectoryNotFoundException("The folder is not there any more.");
        await AtomicFile.WriteAsync(Inside(treeId, fileName), bytes, cancellationToken).ConfigureAwait(false);
    }

    public ValueTask<string> WriteBesideAsync(string documentId, string fileName, ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken = default) =>
        new(Task.Run(() =>
        {
            var folder = Path.GetDirectoryName(Path.GetFullPath(documentId));
            if (folder is null || !Directory.Exists(folder)) throw new NotSupportedException("This file isn't in a linked folder.");
            var taken = Directory.EnumerateFileSystemEntries(folder).Select(entry => Path.GetFileName(entry)!).ToList();
            var free = SaveInsights.FreeFileName(fileName, taken);
            // CreateNew: a file that came since is never written over.
            using var output = new FileStream(Inside(folder, free), FileMode.CreateNew, FileAccess.Write, FileShare.None);
            output.Write(bytes.Span);
            output.Flush(flushToDisk: true);
            return free;
        }, cancellationToken));

    public ValueTask<IReadOnlyList<FolderEntry>> ListTreeAsync(string treeId, CancellationToken cancellationToken = default) =>
        new(Task.Run<IReadOnlyList<FolderEntry>>(() =>
        {
            // A folder that is not there must never read as an empty one: its files would count as deleted.
            var root = new DirectoryInfo(treeId);
            if (!root.Exists) throw new DirectoryNotFoundException("The folder is not there. Was it moved, or is its drive unplugged?");
            var found = new List<FolderEntry>();
            foreach (var file in root.EnumerateFiles("*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0, IgnoreInaccessible = false }))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (IsTheirs(file)) found.Add(new(Path.GetRelativePath(root.FullName, file.FullName).Replace('\\', '/'), file.Length, new(file.LastWriteTimeUtc)));
            }
            return found;
        }, cancellationToken));

    public async ValueTask<byte[]> ReadAsync(string treeId, string path, CancellationToken cancellationToken = default) =>
        await File.ReadAllBytesAsync(Inside(treeId, path), cancellationToken).ConfigureAwait(false);

    public async ValueTask WriteAsync(string treeId, string path, ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(treeId)) throw new DirectoryNotFoundException("The folder is not there any more.");
        await AtomicFile.WriteAsync(Inside(treeId, path), bytes, cancellationToken).ConfigureAwait(false);
    }

    public ValueTask<bool> DeleteAsync(string treeId, string path, CancellationToken cancellationToken = default) =>
        new(Task.Run(() =>
        {
            var file = Inside(treeId, path);
            if (!File.Exists(file)) return false;
            File.Delete(file);
            return true;
        }, cancellationToken));

    // Written halfway by this program: not one of the player's files.
    private static bool IsTheirs(FileInfo file) => !(file.Name.StartsWith('.') && file.Name.EndsWith(".tmp", StringComparison.Ordinal));

    /// <summary>A path in the folder, never one that leads out of it.</summary>
    internal static string Inside(string folder, string path)
    {
        var root = Path.GetFullPath(folder);
        var full = Path.GetFullPath(Path.Combine(root, path));
        var within = root.EndsWith(Path.DirectorySeparatorChar) ? root : root + Path.DirectorySeparatorChar;
        return full.StartsWith(within, StringComparison.Ordinal) ? full : throw new UnauthorizedAccessException($"{path} is not in the folder.");
    }
}
