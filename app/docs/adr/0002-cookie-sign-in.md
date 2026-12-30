# Sign-in uses a cookie, not tokens

The Blazor WebAssembly app and its API are served from the same address, so sign-in uses ASP.NET Core Identity with users in our own database and an HttpOnly, SameSite cookie. We rejected tokens held in browser storage because page scripts can read them, and the product owner ruled out external sign-in and a separate identity server.

## Consequences

Every API request that changes data needs protection against cross-site request forgery.
