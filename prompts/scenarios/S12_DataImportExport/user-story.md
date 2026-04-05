# User Story: Data Import/Export Service

**As a** data analyst,  
**I want to** import data from CSV and JSON files with validation, and export data in multiple formats,  
**So that** I can manage datasets with quality assurance and flexible output options.

## Acceptance Criteria

1. **CSV Import**: The service parses comma-separated CSV data. The first row is the header row (if `HasHeaderRow` is true). Each subsequent row becomes a `DataRecord` with a unique ID.

2. **JSON Import**: The service parses a JSON array of objects. Each object becomes a `DataRecord`.

3. **Field Validation**: Required fields:
   - `"Name"`: must be a non-empty string.
   - `"Email"`: must be a valid email format (contains `@` and a domain).
   - `"Age"`: must be a parseable integer between 0 and 150 (inclusive).
   - Other fields are accepted as-is.

4. **Error Collection**: Each validation error records the row number, field name, invalid value, and error description. Errors are collected per-row.

5. **Stop on First Error**: If `StopOnFirstError` is true, import stops at the first row with a validation error. Otherwise, all rows are processed and errors collected.

6. **Import Results**: Returns total rows, successful rows, failed rows, imported records, errors list, and duration.

7. **CSV Export**: Exports all records as CSV with a header row. Supports field selection (only specified fields are included).

8. **JSON Export**: Exports all records as a JSON array of objects.

9. **Filtering**: Export supports filtering by a field name and value — only records where the field equals the value are included.

10. **Record Management**: Individual records can be retrieved by ID. All records can be cleared.

11. **Validate Without Import**: The `ValidateData` method performs all validation but does not persist any records.

12. **Empty Data**: Importing empty data (no rows or empty string) returns a result with zero rows.

13. **Duration Tracking**: Both import and export operations track their duration.
