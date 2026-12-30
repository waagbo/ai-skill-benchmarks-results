# Cookie sign-in, with no tokens held by browser code

The client is a Blazor WebAssembly app, where bearer tokens would be a common choice, but the product owner asked for what is most secure for a browser application. One server therefore serves both the app and its API, and sign-in uses an HttpOnly, SameSite=Strict cookie that scripts cannot read, with anti-forgery protection on every state-changing request.

## Considered Options

Tokens kept by the client were rejected because any injected script could read them. A separate identity server was ruled out by the product owner.
