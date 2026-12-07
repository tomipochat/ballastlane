using System.Diagnostics.CodeAnalysis;

namespace FeatureFlags.Application.Common;

/// <summary>
/// Outcome of a use case: either a value or an <see cref="Common.Error"/>.
/// </summary>
public sealed class Result<T>
{
    private readonly T? _value;

    private Result(T value)
    {
        _value = value;
        IsSuccess = true;
    }

    private Result(Error error)
    {
        Error = error;
    }

    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess { get; }

    public Error? Error { get; }

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException($"Cannot read the value of a failed result ({Error.Code}).");

#pragma warning disable CA1000, CA2225 // Factory + implicit conversions are the point of this type.
    public static Result<T> Success(T value) => new(value);

    public static Result<T> Failure(Error error) => new(error ?? throw new ArgumentNullException(nameof(error)));

    public static implicit operator Result<T>(T value) => Success(value);

    public static implicit operator Result<T>(Error error) => Failure(error);
#pragma warning restore CA1000, CA2225
}

/// <summary>
/// Value for use cases that succeed without returning data (e.g. delete).
/// </summary>
public readonly record struct Success;
