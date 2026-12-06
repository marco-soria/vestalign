using VestAlign.Application.Abstractions.Messaging;
using VestAlign.Application.Abstractions.Persistence;
using VestAlign.Domain.Common;

namespace VestAlign.Application.UnitTests.Messaging;

/// <summary>Records what the pipeline did, in order.</summary>
internal sealed class Journal
{
    public List<string> Steps { get; } = [];
}

internal sealed record Echo(string Secret) : IQuery<Result<string>>;

internal sealed record Rename(string Name, bool Fail = false) : ICommand<Result>;

internal sealed record Unhandled : IQuery<Result>;

internal sealed class EchoHandler(Journal journal) : IQueryHandler<Echo, Result<string>>
{
    public Task<Result<string>> Handle(Echo query, CancellationToken cancellationToken)
    {
        journal.Steps.Add("handler");
        return Task.FromResult<Result<string>>($"echo:{query.Secret}");
    }
}

internal sealed class RenameHandler(Journal journal) : ICommandHandler<Rename, Result>
{
    public static readonly Error Taken = Error.Conflict("Rename.Taken", "The name is taken.");

    public Task<Result> Handle(Rename command, CancellationToken cancellationToken)
    {
        journal.Steps.Add("handler");
        return Task.FromResult(command.Fail ? Result.Failure(Taken) : Result.Success());
    }
}

/// <summary>Fails a request whose secret or name is empty, with one field error per validator.</summary>
internal sealed class RequiredValidator(Journal journal, string code) : IValidator<Echo>, IValidator<Rename>
{
    public IReadOnlyList<FieldError> Validate(Echo request) => Check("secret", request.Secret);

    public IReadOnlyList<FieldError> Validate(Rename request) => Check("name", request.Name);

    private FieldError[] Check(string field, string value)
    {
        journal.Steps.Add($"validator:{code}");
        return value.Length == 0 ? [new FieldError(field, code, "The field is required.")] : [];
    }
}

internal sealed class FakeUnitOfWork(Journal journal) : IUnitOfWork
{
    public int Saves { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        journal.Steps.Add("save");
        Saves++;
        return Task.FromResult(0);
    }
}
