using System.Reflection;
using VestAlign.Domain.Common;

namespace VestAlign.Application.Messaging;

/// <summary>Builds a failed <typeparamref name="TResponse"/> (<see cref="Result"/> or <c>Result&lt;T&gt;</c>) from an error.</summary>
internal static class ResultFailure<TResponse>
    where TResponse : Result
{
    // Bound once per response type to the type's own static Failure(Error).
    public static readonly Func<Error, TResponse> Create = typeof(TResponse)
        .GetMethod(nameof(Result.Failure), BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly, [typeof(Error)])!
        .CreateDelegate<Func<Error, TResponse>>();
}
