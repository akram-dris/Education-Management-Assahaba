using MediatR;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Entities;
using QuranSchool.Domain.Errors;

namespace QuranSchool.Application.Features.Agreements;

/// <summary>
/// A parent does not agree. Without a child, only that is kept, and no name. A child with an account can no longer log in.
/// </summary>
public record RefuseCommand(Guid ParentId, Guid? AgreementId, Guid? StudentId, int TextVersion, string Language) : IRequest<Result>;

public sealed class RefuseCommandHandler(IAgreementRepository agreements, IUserRepository users) : IRequestHandler<RefuseCommand, Result>
{
    public async Task<Result> Handle(RefuseCommand request, CancellationToken cancellationToken)
    {
        if (AgreementRules.CheckText(request.TextVersion, request.Language) is { } textError)
        {
            return Result.Failure(textError);
        }

        Guid? agreementId = null;
        User? student = null;
        var children = new List<ChildAgreement>();
        if (request.AgreementId is not null || request.StudentId is not null)
        {
            var mine = await agreements.GetByParentIdAsync(request.ParentId, cancellationToken);
            if (AgreementRules.Find(mine, request.AgreementId, request.StudentId) is not { } child)
            {
                return Result.Failure(DomainErrors.Agreement.NotFound);
            }

            // Somebody who agreed takes that back with a withdrawal, unless they are asked about a new text.
            if (!child.MustAnswer)
            {
                return Result.Failure(DomainErrors.Agreement.AlreadyAgreed);
            }

            agreementId = AgreementRules.IdOf(child, request.ParentId, children);
            student = child.StudentId is { } id ? await users.GetByIdAsync(id, cancellationToken) : null;
        }

        var decision = new AgreementDecision(
            agreementId, request.ParentId, AgreementAnswer.Refused, request.TextVersion, request.Language);
        await agreements.AddAsync(children, [decision], student, cancellationToken);
        return Result.Success();
    }
}
