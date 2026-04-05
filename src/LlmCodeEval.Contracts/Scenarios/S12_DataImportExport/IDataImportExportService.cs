using LlmCodeEval.Contracts.Shared;

namespace LlmCodeEval.Contracts.Scenarios.S12_DataImportExport;

public enum ImportFormat
{
    Csv,
    Json
}

public enum ExportFormat
{
    Csv,
    Json
}

public record ImportRequest(
    string Data,
    ImportFormat Format,
    bool HasHeaderRow = true,
    bool StopOnFirstError = false
);

public record ImportResult(
    int TotalRows,
    int SuccessfulRows,
    int FailedRows,
    List<DataRecord> ImportedRecords,
    List<ImportError> Errors,
    TimeSpan Duration
);

public record ImportError(
    int RowNumber,
    string Field,
    string Value,
    string ErrorMessage
);

public record DataRecord(
    Guid Id,
    Dictionary<string, object> Fields,
    DateTime ImportedAt
);

public record ExportRequest(
    ExportFormat Format,
    List<string>? FieldSelection = null, // null = all fields
    string? FilterField = null,
    string? FilterValue = null
);

public record ExportResult(
    string Data,
    ExportFormat Format,
    int RecordCount,
    TimeSpan Duration
);

public record ImportProgress(
    int TotalRows,
    int ProcessedRows,
    int SuccessfulRows,
    int FailedRows,
    double PercentComplete
);

public interface IDataImportExportService
{
    /// <summary>
    /// Imports data from CSV or JSON string. Validates each row/record.
    /// CSV format: comma-delimited, first row is header (if HasHeaderRow is true).
    /// JSON format: array of objects. Each object becomes a DataRecord.
    /// Required fields for validation: "Name" (non-empty string), "Email" (valid email format),
    /// "Age" (integer between 0-150).
    /// </summary>
    Result<ImportResult> ImportData(ImportRequest request);

    /// <summary>
    /// Exports all imported records in the specified format.
    /// Supports field selection (only include specified fields) and filtering.
    /// </summary>
    Result<ExportResult> ExportData(ExportRequest request);

    /// <summary>
    /// Gets the current count of imported records.
    /// </summary>
    int GetRecordCount();

    /// <summary>
    /// Gets a single record by ID.
    /// </summary>
    Result<DataRecord> GetRecordById(Guid recordId);

    /// <summary>
    /// Deletes all imported records.
    /// </summary>
    Result ClearAllData();

    /// <summary>
    /// Validates a data string without importing it. Returns potential errors.
    /// </summary>
    Result<ImportResult> ValidateData(ImportRequest request);
}
