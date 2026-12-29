using FluentValidation;
using MediatR;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Domain.Abstractions;

namespace QuranSchool.Application.Features.Activity.Get;

/// <param name="Action">Added, Changed or Deleted.</param>
/// <param name="Kind">What it was, for example Person or Class.</param>
/// <param name="Fields">The names of the changed fields, without their values.</param>
public record ActivityResponse(
    long Id,
    DateTime At,
    string AdminName,
    string Action,
    string Kind,
    Guid ItemId,
    string Name,
    IReadOnlyList<string> Fields);

public record GetActivityQuery(int Page, int PageSize) : IRequest<Result<PagedList<ActivityResponse>>>;

public class GetActivityQueryValidator : AbstractValidator<GetActivityQuery>
{
    public GetActivityQueryValidator()
    {
        RuleFor(x => x.Page).InclusiveBetween(1, 1_000_000);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}

public sealed class GetActivityQueryHandler(IAdminReadRepository adminRepository)
    : IRequestHandler<GetActivityQuery, Result<PagedList<ActivityResponse>>>
{
    public async Task<Result<PagedList<ActivityResponse>>> Handle(GetActivityQuery request, CancellationToken cancellationToken) =>
        await adminRepository.GetActivityAsync(request.Page, request.PageSize, cancellationToken);
}
