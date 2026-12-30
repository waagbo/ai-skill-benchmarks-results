using System.Net;
using Microsoft.AspNetCore.Components;

namespace TaskBoard.Client.Layout;

public partial class MainLayout
{
    private string? _error;

    protected override async Task OnInitializedAsync()
    {
        if (await Session.LoadAsync() is null)
        {
            var here = Navigation.ToBaseRelativePath(Navigation.Uri);
            Navigation.NavigateTo($"login?returnUrl={Uri.EscapeDataString(here)}", replace: true);
        }
    }

    private async Task SignOutAsync()
    {
        var result = await Api.PostAsync("api/auth/logout");

        // "Unauthorized" means the session is already over: leave the page all the same.
        // A full load drops everything the client was holding.
        if (result.Ok || result.Status == HttpStatusCode.Unauthorized)
        {
            Navigation.NavigateTo("login", forceLoad: true);
        }
        else
        {
            _error = result.Error;
        }
    }
}
