using System.Buffers.Binary;
using System.Security.Cryptography;
using Microsoft.Extensions.Options;

namespace FaceIdManager.Api.Services.Buildings;

public record StoredBuildingModel(
    string FileName,
    string FilePath,
    string FileHash,
    long FileSizeBytes);

public class BuildingModelStorage
{
    private const int GlbHeaderSize = 12;
    private const uint GlbMagic = 0x46546C67;
    private const uint GlbVersion = 2;

    private readonly string _storagePath;
    private readonly long _maxFileSizeBytes;
    private readonly ILogger<BuildingModelStorage> _logger;

    public BuildingModelStorage(
        IOptions<BuildingModelStorageOptions> options,
        IWebHostEnvironment environment,
        ILogger<BuildingModelStorage> logger)
    {
        var settings = options.Value;

        if (settings.MaxFileSizeBytes < GlbHeaderSize)
        {
            throw new InvalidOperationException(
                "Building model maximum file size is too small.");
        }

        _storagePath = Path.GetFullPath(
            settings.StoragePath,
            environment.ContentRootPath);

        _maxFileSizeBytes = settings.MaxFileSizeBytes;
        _logger = logger;
    }

    public bool TryGetPendingFilePath(
        string fileName,
        out string filePath)
    {
        filePath = string.Empty;

        if (string.IsNullOrWhiteSpace(fileName) ||
            !fileName.EndsWith(".glb", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var nameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);

        if (!Guid.TryParseExact(nameWithoutExtension, "N", out _))
        {
            return false;
        }

        var candidatePath = Path.GetFullPath(
            Path.Combine(_storagePath, fileName));

        var storageRoot = _storagePath.TrimEnd(
            Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;

        if (!candidatePath.StartsWith(
                storageRoot,
                StringComparison.Ordinal))
        {
            return false;
        }

        if (!File.Exists(candidatePath))
        {
            return false;
        }

        filePath = candidatePath;
        return true;
    }

    public bool DeletePendingFile(
        string fileName,
        string protectedFilePath)
    {
        if (!TryGetPendingFilePath(fileName, out var filePath))
        {
            return false;
        }

        var protectedPath = Path.GetFullPath(protectedFilePath);

        if (string.Equals(
                filePath,
                protectedPath,
                StringComparison.Ordinal))
        {
            _logger.LogWarning(
                "Pending file deletion skipped because it is protected: {FileName}",
                fileName);

            return false;
        }

        try
        {
            File.Delete(filePath);

            _logger.LogInformation(
                "Pending building model deleted: {FileName}",
                fileName);

            return true;
        }
        catch (IOException exception)
        {
            _logger.LogWarning(
                exception,
                "Failed to delete pending building model: {FileName}",
                fileName);

            return false;
        }
        catch (UnauthorizedAccessException exception)
        {
            _logger.LogWarning(
                exception,
                "Access denied while deleting pending building model: {FileName}",
                fileName);

            return false;
        }
    }

    public bool TryGetStoredFilePath(
        string storedFilePath,
        out string filePath)
    {
        filePath = string.Empty;

        if (string.IsNullOrWhiteSpace(storedFilePath))
        {
            return false;
        }

        if (!string.Equals(
                Path.GetExtension(storedFilePath),
                ".glb",
                StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var candidatePath = Path.GetFullPath(storedFilePath);

        var storageRoot = _storagePath.TrimEnd(
            Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;

        if (!candidatePath.StartsWith(
                storageRoot,
                StringComparison.Ordinal))
        {
            return false;
        }

        if (!File.Exists(candidatePath))
        {
            return false;
        }

        filePath = candidatePath;
        return true;
    }

    public bool DeleteStoredFile(string storedFilePath)
    {
        if (!TryGetStoredFilePath(storedFilePath, out var filePath))
        {
            return false;
        }

        try
        {
            File.Delete(filePath);

            _logger.LogInformation(
                "Stored building model deleted: {FilePath}",
                filePath);

            return true;
        }
        catch (IOException exception)
        {
            _logger.LogWarning(
                exception,
                "Failed to delete stored building model: {FilePath}",
                filePath);

            return false;
        }
        catch (UnauthorizedAccessException exception)
        {
            _logger.LogWarning(
                exception,
                "Access denied while deleting stored building model: {FilePath}",
                filePath);

            return false;
        }
    }

    public async Task<StoredBuildingModel?> GetPendingModelMetadataAsync(
        string fileName,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetPendingFilePath(fileName, out var filePath))
        {
            return null;
        }

        var fileInfo = new FileInfo(filePath);

        if (fileInfo.Length > _maxFileSizeBytes)
        {
            throw new InvalidDataException(
                "GLB file exceeds the maximum allowed size.");
        }

        await using var stream = new FileStream(
            filePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 81920,
            options: FileOptions.Asynchronous);

        var hash = await SHA256.HashDataAsync(
            stream,
            cancellationToken);

        var fileHash = Convert.ToHexString(hash).ToLowerInvariant();

        return new StoredBuildingModel(
            fileName,
            filePath,
            fileHash,
            fileInfo.Length);
    }

    public async Task<StoredBuildingModel> SaveAsync(
        Stream source,
        string originalFileName,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);

        if (!string.Equals(
                Path.GetExtension(originalFileName),
                ".glb",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                "Only GLB files are supported.");
        }

        Directory.CreateDirectory(_storagePath);

        var fileName = $"{Guid.NewGuid():N}.glb";
        var finalPath = Path.Combine(_storagePath, fileName);
        var temporaryPath = $"{finalPath}.uploading";

        try
        {
            long fileSize = 0;
            byte[] hash;

            using (var incrementalHash = IncrementalHash.CreateHash(
                       HashAlgorithmName.SHA256))
            {
                await using (var destination = new FileStream(
                    temporaryPath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None,
                    bufferSize: 81920,
                    options: FileOptions.Asynchronous))
                {
                    var buffer = new byte[81920];
                    int bytesRead;

                    while ((bytesRead = await source.ReadAsync(
                               buffer.AsMemory(0, buffer.Length),
                               cancellationToken)) > 0)
                    {
                        fileSize += bytesRead;

                        if (fileSize > _maxFileSizeBytes)
                        {
                            throw new InvalidDataException(
                                $"GLB file exceeds the maximum size of " +
                                $"{_maxFileSizeBytes} bytes.");
                        }

                        incrementalHash.AppendData(
                            buffer,
                            0,
                            bytesRead);

                        await destination.WriteAsync(
                            buffer.AsMemory(0, bytesRead),
                            cancellationToken);
                    }

                    await destination.FlushAsync(cancellationToken);
                }

                hash = incrementalHash.GetHashAndReset();
            }

            if (fileSize < GlbHeaderSize)
            {
                throw new InvalidDataException(
                    "File is too small to be a valid GLB file.");
            }

            await using (var file = new FileStream(
                temporaryPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: GlbHeaderSize,
                options: FileOptions.Asynchronous))
            {
                var header = new byte[GlbHeaderSize];

                await file.ReadExactlyAsync(
                    header,
                    cancellationToken);

                var magic = BinaryPrimitives.ReadUInt32LittleEndian(
                    header.AsSpan(0, 4));

                var version = BinaryPrimitives.ReadUInt32LittleEndian(
                    header.AsSpan(4, 4));

                var declaredLength = BinaryPrimitives.ReadUInt32LittleEndian(
                    header.AsSpan(8, 4));

                if (magic != GlbMagic)
                {
                    throw new InvalidDataException(
                        "Invalid GLB file signature.");
                }

                if (version != GlbVersion)
                {
                    throw new InvalidDataException(
                        $"Unsupported GLB version: {version}.");
                }

                if (declaredLength != fileSize)
                {
                    throw new InvalidDataException(
                        "GLB header length does not match the actual file size.");
                }
            }

            File.Move(temporaryPath, finalPath);

            var fileHash = Convert.ToHexString(hash).ToLowerInvariant();

            _logger.LogInformation(
                "Building model stored: {FileName}, {FileSize} bytes, SHA256: {FileHash}",
                fileName,
                fileSize,
                fileHash);

            return new StoredBuildingModel(
                fileName,
                finalPath,
                fileHash,
                fileSize);
        }
        catch
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }

            throw;
        }
    }
}
