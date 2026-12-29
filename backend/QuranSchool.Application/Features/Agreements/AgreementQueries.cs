using MediatR;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Domain.Abstractions;
using QuranSchool.Domain.Entities;

namespace QuranSchool.Application.Features.Agreements;

public record GetMyAgreementsQuery(Guid ParentId) : IRequest<Result<MyAgreementsResponse>>;

public sealed class GetMyAgreementsQueryHandler(IAgreementRepository agreements)
    : IRequestHandler<GetMyAgreementsQuery, Result<MyAgreementsResponse>>
{
    public async Task<Result<MyAgreementsResponse>> Handle(GetMyAgreementsQuery request, CancellationToken cancellationToken)
    {
        var children = await agreements.GetByParentIdAsync(request.ParentId, cancellationToken);
        var latest = await agreements.GetLatestOfParentAsync(request.ParentId, cancellationToken);
        return new MyAgreementsResponse(
            AgreementText.CurrentVersion,
            latest is not null,
            latest is { AgreementId: null, Answer: AgreementAnswer.Refused },
            children);
    }
}

public record GetAgreementsQuery : IRequest<Result<List<ChildAgreementResponse>>>;

public sealed class GetAgreementsQueryHandler(IAgreementRepository agreements)
    : IRequestHandler<GetAgreementsQuery, Result<List<ChildAgreementResponse>>>
{
    public async Task<Result<List<ChildAgreementResponse>>> Handle(GetAgreementsQuery request, CancellationToken cancellationToken) =>
        await agreements.GetAllAsync(cancellationToken);
}
