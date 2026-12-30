# Cookie sign-in with the client and API on one origin

The client is Blazor WebAssembly with its own API, and email and password are stored in our own database, with no external sign-in or identity server. One ASP.NET Core server serves both the client and the API from the same address, and sign-in uses ASP.NET Core Identity with an HttpOnly, same-site cookie. We rejected bearer tokens because the browser code would have to store them where injected script can read them.

## Consequences

Cookies are sent automatically, so requests that change data need protection against cross-site request forgery.
