# Hosted Blazor WebAssembly with cookie authentication

We serve the Blazor WebAssembly client from the same ASP.NET Core host as the API. The session is an HttpOnly cookie. This keeps the token out of browser storage and avoids CORS. The alternative was a standalone client with bearer tokens, which needs token storage and refresh logic. The cost is one host that serves both the app and the API, and a deployment where the cookie is same-site.
