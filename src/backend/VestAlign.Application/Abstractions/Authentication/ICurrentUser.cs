namespace VestAlign.Application.Abstractions.Authentication;

/// <summary>
/// The signed-in user. Repositories and read services filter by <see cref="Id"/>, never by a value from the request
/// (AGENTS.md rule 6). Implemented with authentication in Brief #6.
/// </summary>
public interface ICurrentUser
{
    Guid Id { get; }
}
