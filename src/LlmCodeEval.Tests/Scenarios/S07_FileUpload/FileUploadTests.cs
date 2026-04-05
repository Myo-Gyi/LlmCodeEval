using LlmCodeEval.Contracts.Scenarios.S07_FileUpload;
using LlmCodeEval.Tests.TestInfrastructure;
using Xunit;

namespace LlmCodeEval.Tests.Scenarios.S07_FileUpload;

[Scenario("S07_FileUpload")]
public class FileUploadTests
{
    private readonly IFileUploadService? _service;

    public FileUploadTests()
    {
        if (ImplementationLoader.IsConfigured)
            _service = ImplementationLoader.CreateInstance<IFileUploadService>();
    }

    private void EnsureService()
    {
        if (_service == null)
            throw new InvalidOperationException("IMPL_DLL_PATH not set — run via orchestrator.");
    }

    private FileUploadRequest ValidFile(string name = "test.pdf", string contentType = "application/pdf", int sizeKb = 1) =>
        new(name, new byte[sizeKb * 1024], contentType);

    [Fact]
    public void UploadFile_ValidPdf_ReturnsMetadata()
    {
        EnsureService();
        var result = _service!.UploadFile(ValidFile());

        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("test.pdf", result.Data!.FileName);
        Assert.Equal("application/pdf", result.Data.ContentType);
        Assert.True(result.Data.IsVirusScanClean);
        Assert.NotEqual(Guid.Empty, result.Data.FileId);
    }

    [Fact]
    public void UploadFile_TooLarge_Fails()
    {
        EnsureService();
        var options = new FileValidationOptions { MaxFileSizeBytes = 1024 };
        var request = new FileUploadRequest("big.pdf", new byte[2048], "application/pdf");
        var result = _service!.UploadFile(request, options);

        Assert.False(result.Success);
    }

    [Fact]
    public void UploadFile_DisallowedContentType_Fails()
    {
        EnsureService();
        var request = new FileUploadRequest("file.xyz", new byte[100], "application/x-unknown");
        var result = _service!.UploadFile(request);
        Assert.False(result.Success);
    }

    [Fact]
    public void UploadFile_BlockedExtension_Fails()
    {
        EnsureService();
        var request = new FileUploadRequest("malware.exe", new byte[100], "application/pdf");
        var result = _service!.UploadFile(request);
        Assert.False(result.Success);
    }

    [Fact]
    public void UploadFile_VirusInName_FlaggedAsNotClean()
    {
        EnsureService();
        var request = new FileUploadRequest("VIRUS_file.pdf", new byte[100], "application/pdf");
        var result = _service!.UploadFile(request);

        // File may be rejected or flagged depending on implementation
        if (result.Success)
        {
            Assert.False(result.Data!.IsVirusScanClean);
        }
    }

    [Fact]
    public void GetFileMetadata_ExistingFile_ReturnsMetadata()
    {
        EnsureService();
        var uploaded = _service!.UploadFile(ValidFile());
        var result = _service.GetFileMetadata(uploaded.Data!.FileId);

        Assert.True(result.Success);
        Assert.Equal(uploaded.Data.FileId, result.Data!.FileId);
    }

    [Fact]
    public void GetFileMetadata_NonExistent_Fails()
    {
        EnsureService();
        var result = _service!.GetFileMetadata(Guid.NewGuid());
        Assert.False(result.Success);
    }

    [Fact]
    public void DownloadFile_ExistingFile_ReturnsContent()
    {
        EnsureService();
        var content = new byte[] { 1, 2, 3, 4, 5 };
        var request = new FileUploadRequest("data.pdf", content, "application/pdf");
        var uploaded = _service!.UploadFile(request);

        var result = _service.DownloadFile(uploaded.Data!.FileId);

        Assert.True(result.Success);
        Assert.Equal(content, result.Data);
    }

    [Fact]
    public void DownloadFile_NonExistent_Fails()
    {
        EnsureService();
        var result = _service!.DownloadFile(Guid.NewGuid());
        Assert.False(result.Success);
    }

    [Fact]
    public void DeleteFile_ExistingFile_Succeeds()
    {
        EnsureService();
        var uploaded = _service!.UploadFile(ValidFile());
        var result = _service.DeleteFile(uploaded.Data!.FileId);

        Assert.True(result.Success);
        Assert.False(_service.GetFileMetadata(uploaded.Data.FileId).Success);
    }

    [Fact]
    public void DeleteFile_NonExistent_Fails()
    {
        EnsureService();
        var result = _service!.DeleteFile(Guid.NewGuid());
        Assert.False(result.Success);
    }

    [Fact]
    public void ListFiles_NoFilter_ReturnsAll()
    {
        EnsureService();
        _service!.UploadFile(ValidFile("a.pdf", "application/pdf"));
        _service.UploadFile(ValidFile("b.png", "image/png"));

        var files = _service.ListFiles();
        Assert.True(files.Count >= 2);
    }

    [Fact]
    public void ListFiles_WithContentTypeFilter_FiltersCorrectly()
    {
        EnsureService();
        _service!.UploadFile(ValidFile("a.pdf", "application/pdf"));
        _service.UploadFile(ValidFile("b.png", "image/png"));

        var pdfs = _service.ListFiles("application/pdf");
        Assert.All(pdfs, f => Assert.Equal("application/pdf", f.ContentType));
    }

    [Fact]
    public void UploadFile_WithMetadata_PreservesMetadata()
    {
        EnsureService();
        var metadata = new Dictionary<string, string> { { "author", "test" }, { "version", "1.0" } };
        var request = new FileUploadRequest("doc.pdf", new byte[100], "application/pdf", metadata);
        var result = _service!.UploadFile(request);

        Assert.True(result.Success);
        Assert.Equal("test", result.Data!.Metadata["author"]);
    }
}
