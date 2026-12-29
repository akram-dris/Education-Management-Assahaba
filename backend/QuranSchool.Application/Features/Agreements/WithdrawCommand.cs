using MediatR;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Entities;
using QuranSchool.Domain.Errors;

namespace QuranSchool.Application.Features.Agreements;

/// <summary>Takes an agreement back. The child is logged out and can no longer log in, and admins see it.</summary>
public record WithdrawCommand(Guid ParentId, Guid AgreementId) : IRequest<Result>;

public sealed class WithdrawCommandHandler(IAgreementRepository agreements, IUserRepository users) : IRequestHandler<WithdrawCommand, Result>
{
    public async Task<Result> Handle(WithdrawCommand request, CancellationToken cancellationToken)
    {
        var mine = await agreements.GetByParentIdAsync(request.ParentId, cancellationToken);
        if (AgreementRules.Find(mine, request.AgreementId, null) is not { } child)
        {
            return Result.Failure(DomainErrors.Agreement.NotFound);
        }

        if (child.Status != nameof(AgreementAnswer.Agreed))
        {
            return Result.Failure(DomainErrors.Agreement.NotAgreed);
        }

        // The version and the language of the agreement that ends.
        var decision = new AgreementDecision(
            child.Id, request.ParentId, AgreementAnswer.Withdrawn, child.TextVersion!.Value, child.Language!);
        var student = child.StudentId is { } id ? await users.GetByIdAsync(id, cancellationToken) : null;
        await agreements.AddAsync([], [decision], student, cancellationToken);
        return Result.Success();
    }
}
