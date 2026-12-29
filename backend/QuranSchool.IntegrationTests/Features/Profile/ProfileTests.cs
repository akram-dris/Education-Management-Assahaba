using QuranSchool.Application.Features.Files;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using QuranSchool.API.Controllers;
using QuranSchool.Application.Features.Auth.Login;
using QuranSchool.Application.Features.Profile.Get;
using QuranSchool.Application.Features.Submissions;
using QuranSchool.IntegrationTests.Abstractions;
using Xunit;

namespace QuranSchool.IntegrationTests.Features.Profile;

public class ProfileTests : FunctionalTest
{
    [Fact]
    public async Task User_ShouldReadAndChangeTheirOwnProfile()
    {
        (await HttpClient.GetAsync("api/profile")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        await LoginAsync();

        var before = await HttpClient.GetFromJsonAsync<ProfileResponse>("api/profile");
        before!.Username.Should().Be("admin");
        before.Email.Should().BeNull();

        (await HttpClient.PutAsJsonAsync("api/profile", new UpdateProfileRequest("not an email", null, null)))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await HttpClient.PutAsJsonAsync("api/profile", new UpdateProfileRequest("me@example.com", "+1 555", "")))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        var after = await HttpClient.GetFromJsonAsync<ProfileResponse>("api/profile");
        after.Should().Be(before with { Email = "me@example.com", PhoneNumber = "+1 555" });
    }

    [Fact]
    public async Task User_ShouldSetAndRemoveTheirPhoto()
    {
        await LoginAsync();
        var photoId = await UploadAsync([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3], "me.png");
        var pdfId = await UploadAsync("%PDF-1.7 test"u8.ToArray(), "me.pdf");

        (await SetPhotoAsync(pdfId)).Should().Be(HttpStatusCode.BadRequest);
        (await SetPhotoAsync(Guid.NewGuid())).Should().Be(HttpStatusCode.BadRequest);
        (await SetPhotoAsync(photoId)).Should().Be(HttpStatusCode.OK);
        (await GetPhotoIdAsync()).Should().Be(photoId);
        (await HttpClient.GetAsync($"api/files/{photoId}")).StatusCode.Should().Be(HttpStatusCode.OK);

        (await SetPhotoAsync(null)).Should().Be(HttpStatusCode.OK);
        (await GetPhotoIdAsync()).Should().BeNull();
    }

    [Fact]
    public async Task User_ShouldChangeTheirPassword_WithTheCurrentOne()
    {
        (await ChangePasswordAsync("admin123", "blue river 72")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        await LoginAsync();

        var wrong = await ChangePasswordAsync("wrong", "blue river 72");
        wrong.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await wrong.Content.ReadAsStringAsync()).Should().Contain("The current password is wrong.");
        (await ChangePasswordAsync("admin123", "short")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        await LoginAsync();

        (await ChangePasswordAsync("admin123", "blue river 72")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await HttpClient.PostAsJsonAsync("api/auth/login", new LoginCommand("admin", "admin123")))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        await LoginAsync("blue river 72");
    }

    private Task<HttpResponseMessage> ChangePasswordAsync(string current, string changed) =>
        HttpClient.PutAsJsonAsync("api/profile/password", new ChangePasswordRequest(current, changed));

    private async Task LoginAsync(string password = "admin123")
    {
        var response = await HttpClient.PostAsJsonAsync("api/auth/login", new LoginCommand("admin", password));
        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        HttpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);
    }

    private async Task<Guid> UploadAsync(byte[] content, string name)
    {
        using var form = new MultipartFormDataContent { { new ByteArrayContent(content), "file", name } };
        var response = await HttpClient.PostAsync("api/files/upload", form);
        return (await response.Content.ReadFromJsonAsync<StoredFileResponse>())!.Id;
    }

    private async Task<HttpStatusCode> SetPhotoAsync(Guid? fileId) =>
        (await HttpClient.PutAsJsonAsync("api/profile/photo", new SetPhotoRequest(fileId))).StatusCode;

    private async Task<Guid?> GetPhotoIdAsync() =>
        (await HttpClient.GetFromJsonAsync<ProfileResponse>("api/profile"))!.PhotoId;
}
