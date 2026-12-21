namespace NovaStore.Application.DTOs;

public class FileUploadRequest
{
    public required Stream Content { get; set; }
    public required string FileName { get; set; }
    public long Length { get; set; }
    public string Folder { get; set; } = "products";
}

public class FileUploadResult
{
    public bool IsSuccess { get; set; }
    public string? PublicUrl { get; set; }
    public string? ErrorMessage { get; set; }
}

public class OperationResult
{
    public bool IsSuccess { get; set; }
    public string? Message { get; set; }
    public string? ErrorMessage { get; set; }

    public static OperationResult Ok(string? message = null) =>
        new() { IsSuccess = true, Message = message };

    public static OperationResult Fail(string error) =>
        new() { IsSuccess = false, ErrorMessage = error };
}

public class OperationResult<T> : OperationResult
{
    public T? Data { get; set; }

    public static OperationResult<T> Ok(T data, string? message = null) =>
        new() { IsSuccess = true, Data = data, Message = message };

    public new static OperationResult<T> Fail(string error) =>
        new() { IsSuccess = false, ErrorMessage = error };
}
