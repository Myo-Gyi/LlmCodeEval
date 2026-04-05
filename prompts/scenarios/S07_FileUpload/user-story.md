# User Story: File Upload Service

**As a** user,  
**I want to** upload, manage, and download files safely,  
**So that** I can store and retrieve documents with proper validation.

## Acceptance Criteria

1. **Upload File**: Files are uploaded with a file name, binary content, content type, and optional metadata. Returns `FileMetadataDto` with a unique file ID and `UploadedAt` timestamp.

2. **File Size Validation**: Files exceeding the `MaxFileSizeBytes` (default 10 MB) are rejected.

3. **Content Type Validation**: Only allowed content types (`image/jpeg`, `image/png`, `application/pdf`, `text/csv` by default) are accepted. Others are rejected.

4. **Extension Blocking**: Files with blocked extensions (`.exe`, `.bat`, `.cmd`, `.sh`, `.ps1`, `.dll`) are rejected regardless of content type.

5. **Virus Scan Simulation**: Files with `"VIRUS"` anywhere in the file name (case-insensitive) are flagged as `IsVirusScanClean = false` and rejected.

6. **Metadata Extraction**: The service stores file size in bytes, content type, and any custom metadata provided in the request.

7. **Storage Path**: Each file gets a unique storage path (e.g., based on its ID).

8. **Download**: The file content can be retrieved by file ID. Non-existent IDs return an error.

9. **Delete**: Files can be deleted by ID. Non-existent IDs return an error.

10. **List Files**: All files can be listed, optionally filtered by content type.

11. **Custom Validation Options**: The caller can override default validation settings (max size, allowed types, blocked extensions).

12. **Empty File**: Zero-byte files (empty content) are rejected.
