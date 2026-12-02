namespace ECommerce.Api.Contracts;

public sealed record ProductImageResponse(
    string FileName, string Url, long SizeBytes, string ContentType,
    Guid Id, string Path, string FileType, DateTime CreatedDate);
