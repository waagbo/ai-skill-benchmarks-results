using Microsoft.AspNetCore.Http.HttpResults;

namespace TaskBoard.Server.Features;

public static class Validation
{
    public static ValidationProblem Problem(string field, string message) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });
}
