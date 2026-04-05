namespace LlmCodeEval.Contracts.Shared;

public class Result<T>
{
    public bool Success { get; set; }
    public T? Data { get; set; }
    public string? ErrorMessage { get; set; }
    public List<string> ValidationErrors { get; set; } = [];

    public static Result<T> Ok(T data) => new() { Success = true, Data = data };
    public static Result<T> Fail(string error) => new() { Success = false, ErrorMessage = error };
    public static Result<T> ValidationFail(List<string> errors) => new() { Success = false, ValidationErrors = errors };
}

public class Result
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public List<string> ValidationErrors { get; set; } = [];

    public static Result Ok() => new() { Success = true };
    public static Result Fail(string error) => new() { Success = false, ErrorMessage = error };
    public static Result ValidationFail(List<string> errors) => new() { Success = false, ValidationErrors = errors };
}
