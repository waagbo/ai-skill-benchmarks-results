# The browser and the server each have a query engine

The server must give the same rows in the same order as the browser, and the demo server is in .NET. Thus `engine.ts` and `OrderQuery.cs` implement the same rules, and a parity test compares their results. A change to a rule must change both files. We did not run the TypeScript engine on the server, because a .NET server would then need Node.js.
