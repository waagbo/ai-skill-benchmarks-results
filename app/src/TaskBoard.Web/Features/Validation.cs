using Microsoft.AspNetCore.Http.HttpResults;

namespace TaskBoard.Web.Features;

public static class Validation
{
    public static ValidationProblem Problem(string message, string field = "request") =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });
}
