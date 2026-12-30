using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Client.Api;

public sealed partial class ApiClient
{
    /// <summary>Null when sign-in is refused.</summary>
    public async Task<UserDto?> SignInAsync(SignInRequest request) =>
        await UserOrNullAsync(await http.PostAsJsonAsync("api/session", request));

    /// <summary>Null when nobody is signed in.</summary>
    public async Task<UserDto?> GetCurrentUserAsync() => await UserOrNullAsync(await http.GetAsync("api/session"));

    public async Task SignOutAsync()
    {
        var response = await http.DeleteAsync("api/session");
        if (response.StatusCode != HttpStatusCode.Unauthorized) // Unauthorized: already signed out.
            response.EnsureSuccessStatusCode();
    }

    private static async Task<UserDto?> UserOrNullAsync(HttpResponseMessage response)
    {
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<UserDto>();
    }
}
