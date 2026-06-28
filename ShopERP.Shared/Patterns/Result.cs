namespace ShopERP.Shared.Patterns;

/// <summary>Generic result wrapper for operations that return a value.</summary>
public sealed class Result<T>
{
    private Result() { }

    public bool IsSuccess { get; private init; }
    public bool IsFailure => !IsSuccess;
    public T? Value { get; private init; }
    public string Error { get; private init; } = string.Empty;

    public static Result<T> Success(T value) =>
        new() { IsSuccess = true, Value = value };

    public static Result<T> Failure(string error) =>
        new() { IsSuccess = false, Error = error };
}

/// <summary>Generic result wrapper for void operations.</summary>
public sealed class Result
{
    private Result() { }

    public bool IsSuccess { get; private init; }
    public bool IsFailure => !IsSuccess;
    public string Error { get; private init; } = string.Empty;

    public static Result Success() =>
        new() { IsSuccess = true };

    public static Result Failure(string error) =>
        new() { IsSuccess = false, Error = error };
}
