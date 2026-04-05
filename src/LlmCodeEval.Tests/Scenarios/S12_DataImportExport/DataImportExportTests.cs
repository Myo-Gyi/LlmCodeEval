using LlmCodeEval.Contracts.Scenarios.S12_DataImportExport;
using LlmCodeEval.Tests.TestInfrastructure;
using Xunit;

namespace LlmCodeEval.Tests.Scenarios.S12_DataImportExport;

[Scenario("S12_DataImportExport")]
public class DataImportExportTests
{
    private readonly IDataImportExportService? _service;

    public DataImportExportTests()
    {
        if (ImplementationLoader.IsConfigured)
            _service = ImplementationLoader.CreateInstance<IDataImportExportService>();
    }

    private void EnsureService()
    {
        if (_service == null)
            throw new InvalidOperationException("IMPL_DLL_PATH not set — run via orchestrator.");
    }

    private const string ValidCsv = "Name,Email,Age\nAlice,alice@example.com,30\nBob,bob@example.com,25";
    private const string ValidJson = """[{"Name":"Alice","Email":"alice@example.com","Age":30},{"Name":"Bob","Email":"bob@example.com","Age":25}]""";

    [Fact]
    public void ImportData_ValidCsv_ReturnsSuccess()
    {
        EnsureService();
        var request = new ImportRequest(ValidCsv, ImportFormat.Csv);
        var result = _service!.ImportData(request);

        Assert.True(result.Success);
        Assert.Equal(2, result.Data!.TotalRows);
        Assert.Equal(2, result.Data.SuccessfulRows);
        Assert.Equal(0, result.Data.FailedRows);
        Assert.Equal(2, result.Data.ImportedRecords.Count);
    }

    [Fact]
    public void ImportData_ValidJson_ReturnsSuccess()
    {
        EnsureService();
        var request = new ImportRequest(ValidJson, ImportFormat.Json);
        var result = _service!.ImportData(request);

        Assert.True(result.Success);
        Assert.Equal(2, result.Data!.TotalRows);
        Assert.Equal(2, result.Data.SuccessfulRows);
    }

    [Fact]
    public void ImportData_InvalidEmail_RecordsError()
    {
        EnsureService();
        var csv = "Name,Email,Age\nAlice,not-email,30";
        var request = new ImportRequest(csv, ImportFormat.Csv);
        var result = _service!.ImportData(request);

        Assert.True(result.Success);
        Assert.Equal(1, result.Data!.FailedRows);
        Assert.NotEmpty(result.Data.Errors);
    }

    [Fact]
    public void ImportData_InvalidAge_RecordsError()
    {
        EnsureService();
        var csv = "Name,Email,Age\nAlice,alice@example.com,200";
        var request = new ImportRequest(csv, ImportFormat.Csv);
        var result = _service!.ImportData(request);

        Assert.True(result.Success);
        Assert.Equal(1, result.Data!.FailedRows);
        Assert.NotEmpty(result.Data.Errors);
    }

    [Fact]
    public void ImportData_EmptyName_RecordsError()
    {
        EnsureService();
        var csv = "Name,Email,Age\n,alice@example.com,30";
        var request = new ImportRequest(csv, ImportFormat.Csv);
        var result = _service!.ImportData(request);

        Assert.True(result.Success);
        Assert.Equal(1, result.Data!.FailedRows);
    }

    [Fact]
    public void ImportData_StopOnFirstError_StopsEarly()
    {
        EnsureService();
        var csv = "Name,Email,Age\n,bad@x.com,30\nAlice,alice@example.com,25";
        var request = new ImportRequest(csv, ImportFormat.Csv, StopOnFirstError: true);
        var result = _service!.ImportData(request);

        Assert.True(result.Success);
        Assert.True(result.Data!.FailedRows >= 1);
        Assert.Equal(0, result.Data.SuccessfulRows);
    }

    [Fact]
    public void ImportData_EmptyData_Fails()
    {
        EnsureService();
        var request = new ImportRequest("", ImportFormat.Csv);
        var result = _service!.ImportData(request);
        Assert.False(result.Success);
    }

    [Fact]
    public void ExportData_CsvFormat_ReturnsValidCsv()
    {
        EnsureService();
        _service!.ImportData(new ImportRequest(ValidCsv, ImportFormat.Csv));

        var result = _service.ExportData(new ExportRequest(ExportFormat.Csv));

        Assert.True(result.Success);
        Assert.Equal(2, result.Data!.RecordCount);
        Assert.Contains("Alice", result.Data.Data);
        Assert.Contains("Bob", result.Data.Data);
    }

    [Fact]
    public void ExportData_JsonFormat_ReturnsValidJson()
    {
        EnsureService();
        _service!.ImportData(new ImportRequest(ValidCsv, ImportFormat.Csv));

        var result = _service.ExportData(new ExportRequest(ExportFormat.Json));

        Assert.True(result.Success);
        Assert.Contains("Alice", result.Data!.Data);
    }

    [Fact]
    public void ExportData_WithFieldSelection_OnlyIncludesSelected()
    {
        EnsureService();
        _service!.ImportData(new ImportRequest(ValidCsv, ImportFormat.Csv));

        var result = _service.ExportData(new ExportRequest(ExportFormat.Csv, FieldSelection: ["Name"]));

        Assert.True(result.Success);
        Assert.Contains("Alice", result.Data!.Data);
    }

    [Fact]
    public void ExportData_WithFilter_FiltersRecords()
    {
        EnsureService();
        _service!.ImportData(new ImportRequest(ValidCsv, ImportFormat.Csv));

        var result = _service.ExportData(new ExportRequest(ExportFormat.Csv, FilterField: "Name", FilterValue: "Alice"));

        Assert.True(result.Success);
        Assert.Equal(1, result.Data!.RecordCount);
        Assert.Contains("Alice", result.Data.Data);
    }

    [Fact]
    public void GetRecordCount_ReturnsCorrectCount()
    {
        EnsureService();
        _service!.ImportData(new ImportRequest(ValidCsv, ImportFormat.Csv));
        Assert.Equal(2, _service.GetRecordCount());
    }

    [Fact]
    public void GetRecordById_ExistingRecord_ReturnsRecord()
    {
        EnsureService();
        var importResult = _service!.ImportData(new ImportRequest(ValidCsv, ImportFormat.Csv));
        var firstId = importResult.Data!.ImportedRecords.First().Id;

        var result = _service.GetRecordById(firstId);

        Assert.True(result.Success);
        Assert.Equal(firstId, result.Data!.Id);
    }

    [Fact]
    public void GetRecordById_NonExistent_Fails()
    {
        EnsureService();
        var result = _service!.GetRecordById(Guid.NewGuid());
        Assert.False(result.Success);
    }

    [Fact]
    public void ClearAllData_RemovesEverything()
    {
        EnsureService();
        _service!.ImportData(new ImportRequest(ValidCsv, ImportFormat.Csv));

        var result = _service.ClearAllData();
        Assert.True(result.Success);
        Assert.Equal(0, _service.GetRecordCount());
    }

    [Fact]
    public void ValidateData_ValidCsv_ReturnsNoErrors()
    {
        EnsureService();
        var request = new ImportRequest(ValidCsv, ImportFormat.Csv);
        var result = _service!.ValidateData(request);

        Assert.True(result.Success);
        Assert.Equal(0, result.Data!.FailedRows);
    }

    [Fact]
    public void ValidateData_InvalidData_ReturnsErrors()
    {
        EnsureService();
        var csv = "Name,Email,Age\n,bad,999";
        var request = new ImportRequest(csv, ImportFormat.Csv);
        var result = _service!.ValidateData(request);

        Assert.True(result.Success);
        Assert.True(result.Data!.FailedRows > 0);
        Assert.NotEmpty(result.Data.Errors);
    }

    [Fact]
    public void ValidateData_DoesNotActuallyImport()
    {
        EnsureService();
        _service!.ClearAllData();
        var request = new ImportRequest(ValidCsv, ImportFormat.Csv);
        _service.ValidateData(request);
        Assert.Equal(0, _service.GetRecordCount());
    }
}
