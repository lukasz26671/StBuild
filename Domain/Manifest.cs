namespace StBuild.Domain;

public sealed record FileEntry(
    string Path,          // relative, forward slashes
    long Size,
    long LastWriteUtcTicks,
    string Sha256Hex
);

public sealed record Manifest(
    int Version,
    DateTime CreatedUtc,
    List<FileEntry> Files
);