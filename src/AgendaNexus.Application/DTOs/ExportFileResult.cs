namespace AgendaNexus.Application.DTOs;

public sealed record ExportFileResult(
    byte[] Content,
    string ContentType,
    string FileName);
