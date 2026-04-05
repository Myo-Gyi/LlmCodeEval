using LlmCodeEval.Contracts.Shared;

namespace LlmCodeEval.Contracts.Scenarios.S07_FileUpload;

public record FileUploadRequest(
    string FileName,
    byte[] Content,
    string ContentType,
    Dictionary<string, string>? Metadata = null
);

public record FileMetadataDto(
    Guid FileId,
    string FileName,
    string ContentType,
    long FileSizeBytes,
    string StoragePath,
    Dictionary<string, string> Metadata,
    DateTime UploadedAt,
    bool IsVirusScanClean
);

public record FileValidationOptions
{
    public long MaxFileSizeBytes { get; init; } = 10 * 1024 * 1024; // 10 MB
    public List<string> AllowedContentTypes { get; init; } =
        ["image/jpeg", "image/png", "application/pdf", "text/csv"];
    public List<string> BlockedExtensions { get; init; } =
        [".exe", ".bat", ".cmd", ".sh", ".ps1", ".dll"];
}

public interface IFileUploadService
{
    /// <summary>
    /// Uploads a file. Validates file size, content type, and extension.
    /// Performs virus scan simulation (files with "VIRUS" in the name are flagged).
    /// Extracts metadata and stores the file.
    /// </summary>
    Result<FileMetadataDto> UploadFile(FileUploadRequest request, FileValidationOptions? options = null);

    /// <summary>
    /// Retrieves file metadata by file ID.
    /// </summary>
    Result<FileMetadataDto> GetFileMetadata(Guid fileId);

    /// <summary>
    /// Retrieves the file content (bytes) by file ID.
    /// </summary>
    Result<byte[]> DownloadFile(Guid fileId);

    /// <summary>
    /// Deletes a file by its ID.
    /// </summary>
    Result DeleteFile(Guid fileId);

    /// <summary>
    /// Lists all uploaded files, optionally filtered by content type.
    /// </summary>
    List<FileMetadataDto> ListFiles(string? contentTypeFilter = null);
}
