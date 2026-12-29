using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuranSchool.API.Controllers;
using QuranSchool.Application.Abstractions.Authentication;
using QuranSchool.Application.Abstractions.Persistence;
using QuranSchool.Application.Features.Agreements;
using QuranSchool.Application.Features.Auth.Login;
using QuranSchool.Application.Features.Auth.Refresh;
using QuranSchool.Application.Features.Dashboard.Get;
using QuranSchool.Application.Features.Users.GetAll;
using QuranSchool.Application.Features.Users.GetById;
using QuranSchool.Application.Features.Users.Register;
using QuranSchool.Domain.Entities;
using QuranSchool.Domain.Enums;
using QuranSchool.Infrastructure.Persistence;
using QuranSchool.IntegrationTests.Abstractions;
using Xunit;

namespace QuranSchool.IntegrationTests.Features.Parents;

/// <summary>A child only gets an account after a parent agreed. All of the people are invented.</summary>
public class AgreementTests : FunctionalTest
{
    private const string Password = "blue river 7";
    private const string Mine = "api/parents/agreements";
    private const string Refuse = Mine + "/refuse";

    private Guid _karim, _nadia, _oldStudent;

    private async Task ArrangeAsync()
    {
        await ChangeAsync((context, services) =>
        {
            var hash = services.GetRequiredService<IPasswordHasher>().Hash(Password);
            var karim = User.Create("karim", hash, "Karim Bensalem", UserRole.Parent).Value;
            var nadia = User.Create("nadia", hash, "Nadia Haddad", UserRole.Parent).Value;
            // From before parents were asked.
            var old = User.Create("yanis", hash, "Yanis Haddad", UserRole.Student).Value;
            context.AddRange(karim, nadia, old, ParentStudent.Create(nadia.Id, old.Id).Value);
            (_karim, _nadia, _oldStudent) = (karim.Id, nadia.Id, old.Id);
        });
    }

    private async Task ChangeAsync(Action<ApplicationDbContext, IServiceProvider> change)
    {
        using var scope = ServiceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        change(context, scope.ServiceProvider);
        await context.SaveChangesAsync();
    }

    private Task<HttpResponseMessage> SendLoginAsync(string username, string password = Password)
    {
        HttpClient.DefaultRequestHeaders.Authorization = null;
        return HttpClient.PostAsJsonAsync("api/auth/login", new LoginCommand(username, password, true));
    }

    private async Task<LoginResponse> LoginAsync(string username, string password = Password)
    {
        var login = (await (await SendLoginAsync(username, password)).Content.ReadFromJsonAsync<LoginResponse>())!;
        HttpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);
        return login;
    }

    private Task<LoginResponse> LoginAdminAsync() => LoginAsync("admin", "admin123");

    private Task<HttpResponseMessage> AgreeAsync(params AgreedChild[] children) =>
        HttpClient.PostAsJsonAsync(Mine, new AgreeRequest([.. children], 1, "en"));

    private static AgreedChild New(string name) => new(FullName: name, Agrees: true);

    private async Task<MyAgreementsResponse> GetMineAsync() => (await HttpClient.GetFromJsonAsync<MyAgreementsResponse>(Mine))!;

    private async Task<List<ChildAgreementResponse>> GetAllAsync() =>
        (await HttpClient.GetFromJsonAsync<List<ChildAgreementResponse>>("api/agreements"))!;

    private Task<HttpResponseMessage> RegisterAsync(string username, Guid? agreementId, string fullName = "") =>
        HttpClient.PostAsJsonAsync(
            "api/users/register", new RegisterUserCommand(username, Password, fullName, UserRole.Student, agreementId));

    private static async Task ShouldFailAsync(Task<HttpResponseMessage> request, HttpStatusCode status, string code)
    {
        var response = await request;
        response.StatusCode.Should().Be(status);
        (await response.Content.ReadFromJsonAsync<ProblemDetails>())!.Type.Should().Be(code);
    }

    private static async Task ShouldSucceedAsync(Task<HttpResponseMessage> request) =>
        (await request).StatusCode.Should().Be(HttpStatusCode.OK);

    /// <summary>Karim agrees for Sara, and an admin opens her account.</summary>
    private async Task<(Guid AgreementId, Guid StudentId)> AddSaraAsync()
    {
        await LoginAsync("karim");
        await ShouldSucceedAsync(AgreeAsync(New("Sara Bensalem")));
        var agreementId = (await GetMineAsync()).Children.Single().Id!.Value;
        await LoginAdminAsync();
        var response = await RegisterAsync("sara", agreementId);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (agreementId, await response.Content.ReadFromJsonAsync<Guid>());
    }

    [Fact]
    public async Task Agreements_ShouldBeSavedForEachChild_AndOpenTheirAccounts()
    {
        await ArrangeAsync();
        await LoginAsync("karim");
        var before = await GetMineAsync();
        (before.HasAnswered, before.HasRefused, before.TextVersion).Should().Be((false, false, 1));
        before.Children.Should().BeEmpty();

        await ShouldSucceedAsync(HttpClient.PostAsJsonAsync(
            Mine, new AgreeRequest([New("  Amine Bensalem "), New("Sara Bensalem")], 1, "fr")));
        var mine = await GetMineAsync();
        mine.HasAnswered.Should().BeTrue();
        mine.Children.Select(c => (c.ChildName, c.Status, c.StudentId, c.MustAnswer, c.TextVersion, c.Language, c.ParentName))
            .Should().Equal(
                ("Amine Bensalem", "Agreed", null, false, 1, "fr", "Karim Bensalem"),
                ("Sara Bensalem", "Agreed", null, false, 1, "fr", "Karim Bensalem"));
        mine.Children[0].DecidedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));

        await LoginAdminAsync();
        // The name is the one the parent agreed for, whatever the admin sends.
        var response = await RegisterAsync("amine", mine.Children[0].Id, "Somebody Else");
        var student = await HttpClient.GetFromJsonAsync<UserDetailsResponse>(
            $"api/users/{await response.Content.ReadFromJsonAsync<Guid>()}");
        student!.FullName.Should().Be("Amine Bensalem");
        student.Parents.Select(p => p.Id).Should().Equal(_karim);
        student.Agreements.Select(a => (a.Answer, a.ParentName, a.TextVersion, a.Language))
            .Should().Equal(("Agreed", "Karim Bensalem", 1, "fr"));

        await LoginAsync("karim");
        (await HttpClient.GetFromJsonAsync<List<UserResponse>>("api/parents/children"))!.Select(c => c.FullName)
            .Should().Equal("Amine Bensalem");
        // The name is now kept in one place only.
        await ChangeAsync((context, _) => context.ChildAgreements.Select(a => a.ChildName)
            .Should().BeEquivalentTo([null, "Sara Bensalem"]));
        await ShouldSucceedAsync(SendLoginAsync("amine"));
    }

    [Fact]
    public async Task Student_ShouldNotGetAnAccount_WithoutAnAgreement()
    {
        await ArrangeAsync();
        await LoginAdminAsync();
        await ShouldFailAsync(RegisterAsync("sara", null, "Sara Bensalem"), HttpStatusCode.BadRequest, "Agreement.Required");
        await ShouldFailAsync(RegisterAsync("sara", Guid.NewGuid()), HttpStatusCode.BadRequest, "Agreement.Required");

        var (agreementId, _) = await AddSaraAsync();
        // One agreement is for one child.
        await ShouldFailAsync(RegisterAsync("other", agreementId), HttpStatusCode.Conflict, "Agreement.AccountExists");

        await LoginAsync("karim");
        await AgreeAsync(New("Amine Bensalem"));
        var amine = (await GetMineAsync()).Children.Single(c => c.ChildName == "Amine Bensalem").Id;
        await ShouldSucceedAsync(HttpClient.PostAsync($"{Mine}/{amine}/withdraw", null));
        await LoginAdminAsync();
        await ShouldFailAsync(RegisterAsync("amine", amine), HttpStatusCode.BadRequest, "Agreement.Required");
        await ChangeAsync((context, _) => context.Users.Any(u => u.Username == "amine" || u.Username == "other").Should().BeFalse());
    }

    [Fact]
    public async Task Account_ShouldOnlyBeOpenedOnce_WhenTwoAdminsUseTheSameAgreement()
    {
        await ArrangeAsync();
        await LoginAsync("karim");
        await AgreeAsync(New("Sara Bensalem"));
        var id = (await GetMineAsync()).Children.Single().Id;
        await LoginAdminAsync();

        var answers = await Task.WhenAll(RegisterAsync("sara1", id), RegisterAsync("sara2", id));

        answers.Select(a => a.StatusCode).Should().BeEquivalentTo([HttpStatusCode.OK, HttpStatusCode.Conflict]);
        await ChangeAsync((context, _) => context.Users.Count(u => u.Username.StartsWith("sara")).Should().Be(1));
    }

    [Fact]
    public async Task Account_ShouldNotBeOpened_WhenTheParentWithdrawsAtTheSameMoment()
    {
        await ArrangeAsync();
        await LoginAsync("karim");
        await AgreeAsync(New("Sara Bensalem"));
        using var scope = ServiceProvider.CreateScope();
        var agreements = scope.ServiceProvider.GetRequiredService<IAgreementRepository>();
        // The admin's request has already read the agreement...
        var agreement = (await agreements.GetAsync((await GetMineAsync()).Children.Single().Id!.Value))!;
        // ...when the parent takes it back.
        await ShouldSucceedAsync(HttpClient.PostAsync($"{Mine}/{agreement.Id}/withdraw", null));

        var sara = User.Create("sara", "hash", "Sara Bensalem", UserRole.Student).Value;
        var opened = await agreements.OpenAccountAsync(sara, ParentStudent.Create(_karim, sara.Id).Value, agreement);

        opened.Error.Code.Should().Be("Agreement.Required");
        await ChangeAsync((context, _) => context.Users.Any(u => u.Username == "sara").Should().BeFalse());
    }

    [Fact]
    public async Task Agreement_ShouldBeRefused_WhenItIsNotComplete()
    {
        await ArrangeAsync();
        await LoginAsync("karim");
        var bad = HttpStatusCode.BadRequest;
        await ShouldFailAsync(AgreeAsync(), bad, "Agreement.InvalidCount");
        await ShouldFailAsync(AgreeAsync([.. Enumerable.Range(0, 11).Select(i => New($"Child {i}"))]), bad, "Agreement.InvalidCount");
        await ShouldFailAsync(AgreeAsync(New("Amine Bensalem"), null!), bad, "Agreement.InvalidChild");
        await ShouldFailAsync(AgreeAsync(New(" ")), bad, "Agreement.InvalidChild");
        await ShouldFailAsync(AgreeAsync(New(new string('a', 101))), bad, "Agreement.InvalidChild");
        // All of them or none: Amine is not saved either.
        await ShouldFailAsync(AgreeAsync(New("Amine Bensalem"), new AgreedChild(FullName: "Sara Bensalem")), bad, "Agreement.NotTicked");
        await ShouldFailAsync(AgreeAsync(New("Amine Bensalem"), New("amine  bensalem")), HttpStatusCode.Conflict, "Agreement.AlreadyAgreed");
        await ShouldFailAsync(
            HttpClient.PostAsJsonAsync(Mine, new AgreeRequest([New("Amine Bensalem")], 2, "en")), HttpStatusCode.Conflict, "Agreement.OldText");
        await ShouldFailAsync(
            HttpClient.PostAsJsonAsync(Mine, new AgreeRequest([New("Amine Bensalem")], 1, "xx")), bad, "Agreement.UnknownLanguage");
        (await GetMineAsync()).Children.Should().BeEmpty();

        await ShouldSucceedAsync(AgreeAsync(New("Amine Bensalem")));
        await ShouldFailAsync(AgreeAsync(New("Amine Bensalem")), HttpStatusCode.Conflict, "Agreement.AlreadyAgreed");
        var id = (await GetMineAsync()).Children.Single().Id;
        await ShouldFailAsync(AgreeAsync(new AgreedChild(id, Agrees: true)), HttpStatusCode.Conflict, "Agreement.AlreadyAgreed");
    }

    [Fact]
    public async Task Parent_ShouldOnlyDecideForTheirOwnChild()
    {
        await ArrangeAsync();
        var (agreementId, studentId) = await AddSaraAsync();

        await LoginAsync("nadia");
        var missing = HttpStatusCode.NotFound;
        const string code = "Agreement.NotFound";
        await ShouldFailAsync(HttpClient.PostAsync($"{Mine}/{agreementId}/withdraw", null), missing, code);
        await ShouldFailAsync(AgreeAsync(new AgreedChild(agreementId, Agrees: true)), missing, code);
        await ShouldFailAsync(AgreeAsync(new AgreedChild(StudentId: studentId, Agrees: true)), missing, code);
        await ShouldFailAsync(HttpClient.PostAsJsonAsync(Refuse, new RefuseRequest(1, "en", agreementId)), missing, code);
        await ShouldFailAsync(HttpClient.PostAsJsonAsync(Refuse, new RefuseRequest(1, "en", null, studentId)), missing, code);
        (await GetMineAsync()).Children.Select(c => c.ChildName).Should().Equal("Yanis Haddad");

        // An admin unlinked Karim, so Sara is no longer his to decide about.
        await LoginAdminAsync();
        await HttpClient.DeleteAsync($"api/users/{_karim}/students/{studentId}");
        await LoginAsync("karim");
        await ShouldFailAsync(HttpClient.PostAsync($"{Mine}/{agreementId}/withdraw", null), missing, code);
        await ShouldSucceedAsync(SendLoginAsync("sara"));
    }

    [Fact]
    public async Task OtherRoles_ShouldNotDecide()
    {
        await ArrangeAsync();
        await AddSaraAsync();
        foreach (var (user, password) in new[] { ("admin", "admin123"), ("sara", Password) })
        {
            await LoginAsync(user, password);
            (await HttpClient.GetAsync(Mine)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await AgreeAsync(New("Amine Bensalem"))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await HttpClient.PostAsJsonAsync(Refuse, new RefuseRequest(1, "en"))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        await LoginAsync("karim");
        (await HttpClient.GetAsync("api/agreements")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        HttpClient.DefaultRequestHeaders.Authorization = null;
        (await HttpClient.GetAsync(Mine)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await HttpClient.GetAsync("api/agreements")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Withdrawal_ShouldBlockTheLogin_AndKeepTheHistory()
    {
        await ArrangeAsync();
        var (agreementId, studentId) = await AddSaraAsync();
        var sara = await LoginAsync("sara");

        await LoginAsync("karim");
        var withdraw = $"{Mine}/{agreementId}/withdraw";
        await ShouldSucceedAsync(HttpClient.PostAsync(withdraw, null));
        await ShouldFailAsync(HttpClient.PostAsync(withdraw, null), HttpStatusCode.Conflict, "Agreement.NotAgreed");

        // The phone that was logged in stops too.
        HttpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sara.Token);
        (await HttpClient.GetAsync("api/profile")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        HttpClient.DefaultRequestHeaders.Authorization = null;
        (await HttpClient.PostAsJsonAsync("api/auth/refresh", new RefreshSessionCommand(sara.RefreshToken!)))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        await ShouldFailAsync(SendLoginAsync("sara"), HttpStatusCode.Unauthorized, "Auth.NoAgreement");
        await ShouldFailAsync(SendLoginAsync("sara", "wrong"), HttpStatusCode.Unauthorized, "Auth.InvalidCredentials");

        await LoginAdminAsync();
        (await HttpClient.GetFromJsonAsync<DashboardResponse>("api/dashboard"))!.BlockedStudents.Should().Be(1);
        // A new password does not open the account again.
        await HttpClient.PutAsJsonAsync($"api/users/{studentId}", new { fullName = "Sara Bensalem", password = "green river 8" });
        await ShouldFailAsync(SendLoginAsync("sara", "green river 8"), HttpStatusCode.Unauthorized, "Auth.NoAgreement");

        await LoginAsync("karim");
        await ShouldSucceedAsync(AgreeAsync(new AgreedChild(agreementId, Agrees: true)));
        await ShouldSucceedAsync(SendLoginAsync("sara", "green river 8"));
        await LoginAdminAsync();
        (await HttpClient.GetFromJsonAsync<UserDetailsResponse>($"api/users/{studentId}"))!.Agreements
            .Select(a => a.Answer).Should().Equal("Agreed", "Withdrawn", "Agreed");
        (await HttpClient.GetFromJsonAsync<DashboardResponse>("api/dashboard"))!.BlockedStudents.Should().Be(0);
    }

    [Fact]
    public async Task Refusal_ShouldKeepNoName_AndLetTheParentAgreeLater()
    {
        await ArrangeAsync();
        await LoginAsync("karim");
        await ShouldSucceedAsync(HttpClient.PostAsJsonAsync(Refuse, new RefuseRequest(1, "fr")));
        var mine = await GetMineAsync();
        (mine.HasAnswered, mine.HasRefused, mine.Children.Count).Should().Be((true, true, 0));

        await LoginAdminAsync();
        var row = (await GetAllAsync()).Single(r => r.ParentId == _karim);
        (row.Status, row.ChildName, row.Language).Should().Be(("Refused", null, "fr"));

        await LoginAsync("karim");
        await ShouldSucceedAsync(AgreeAsync(New("Sara Bensalem")));
        (await GetMineAsync()).HasRefused.Should().BeFalse();
        await LoginAdminAsync();
        (await GetAllAsync()).Where(r => r.ParentId == _karim).Select(r => (r.Status, r.ChildName))
            .Should().Equal(("Agreed", "Sara Bensalem"));
    }

    [Fact]
    public async Task StudentFromBefore_ShouldKeepWorking_UntilTheParentRefuses()
    {
        await ArrangeAsync();
        await ShouldSucceedAsync(SendLoginAsync("yanis"));
        await LoginAdminAsync();
        (await GetAllAsync()).Select(r => (r.ParentName, r.ChildName, r.Status)).Should().Equal(
            ("Karim Bensalem", null, "Waiting"), ("Nadia Haddad", "Yanis Haddad", "Waiting"));

        await LoginAsync("nadia");
        var child = (await GetMineAsync()).Children.Single();
        (child.StudentId, child.Id, child.MustAnswer).Should().Be((_oldStudent, null, true));
        await ShouldSucceedAsync(HttpClient.PostAsJsonAsync(Refuse, new RefuseRequest(1, "en", null, _oldStudent)));
        await ShouldFailAsync(SendLoginAsync("yanis"), HttpStatusCode.Unauthorized, "Auth.NoAgreement");

        await LoginAsync("nadia");
        await ShouldSucceedAsync(AgreeAsync(new AgreedChild(StudentId: _oldStudent, Agrees: true)));
        (await GetMineAsync()).Children.Single().Status.Should().Be("Agreed");
        await ShouldSucceedAsync(SendLoginAsync("yanis"));
    }

    [Fact]
    public async Task SecondParent_ShouldSeeTheDecision_AndCanAgreeAgain()
    {
        await ArrangeAsync();
        var (agreementId, studentId) = await AddSaraAsync();
        await HttpClient.PostAsJsonAsync($"api/users/{_nadia}/students", studentId);
        await LoginAsync("karim");
        await HttpClient.PostAsync($"{Mine}/{agreementId}/withdraw", null);

        await LoginAsync("nadia");
        var sara = (await GetMineAsync()).Children.Single(c => c.StudentId == studentId);
        (sara.Status, sara.ParentName).Should().Be(("Withdrawn", "Karim Bensalem"));
        await ShouldSucceedAsync(AgreeAsync(new AgreedChild(agreementId, Agrees: true)));
        await ShouldSucceedAsync(SendLoginAsync("sara"));
    }

    [Fact]
    public async Task Parent_ShouldBeAskedAgain_WhenTheTextChanged()
    {
        await ArrangeAsync();
        var (agreementId, _) = await AddSaraAsync();
        await ChangeAsync((context, _) => context.AgreementDecisions.ExecuteUpdate(d => d.SetProperty(x => x.TextVersion, 0)));

        await LoginAsync("karim");
        (await GetMineAsync()).Children.Single().MustAnswer.Should().BeTrue();
        await ShouldSucceedAsync(SendLoginAsync("sara"));
        await LoginAsync("karim");
        await ShouldSucceedAsync(AgreeAsync(new AgreedChild(agreementId, Agrees: true)));
        (await GetMineAsync()).Children.Single().MustAnswer.Should().BeFalse();
        await ChangeAsync((context, _) => context.AgreementDecisions.OrderBy(d => d.Id).Select(d => d.TextVersion)
            .Should().Equal(0, 1));
    }

    [Fact]
    public async Task ChildWhoLeft_ShouldNoLongerBeListed()
    {
        await ArrangeAsync();
        var (_, studentId) = await AddSaraAsync();
        await HttpClient.DeleteAsync($"api/users/{studentId}");
        (await GetAllAsync()).Should().NotContain(r => r.ChildName == "Sara Bensalem");

        await LoginAsync("karim");
        var mine = await GetMineAsync();
        mine.Children.Should().BeEmpty();
        mine.HasAnswered.Should().BeTrue();
        // The same child can come back, with a new agreement.
        await ShouldSucceedAsync(AgreeAsync(New("Sara Bensalem")));
    }
}
