using Microsoft.AspNetCore.Components;
using TaskBoard.Client.State;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Pages;

public partial class Login
{
    private string _email = "";
    private string _password = "";
    private string? _error;
    private bool _busy;

    [SupplyParameterFromQuery]
    public string? ReturnUrl { get; set; }

    protected override async Task OnInitializedAsync()
    {
        if (await Session.LoadAsync() is not null)
        {
            Continue();
        }
    }

    private async Task SignInAsync()
    {
        _busy = true;
        var result = await Api.PostAsync<UserDto>("api/auth/login", new LoginRequest(_email, _password));
        _busy = false;

        if (result.Value is { } user)
        {
            Session.SignedIn(user);
            Continue();
        }
        else
        {
            _error = result.Error;
        }
    }

    private void Continue() => Navigation.NavigateTo(ReturnPath.Resolve(Navigation.BaseUri, ReturnUrl), replace: true);
}
