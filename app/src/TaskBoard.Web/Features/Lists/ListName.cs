using Microsoft.AspNetCore.Http.HttpResults;
using TaskBoard.Contracts;
using TaskBoard.Web.Domain;

namespace TaskBoard.Web.Features.Lists;

internal static class ListName
{
    public static string? Clean(ListNameRequest request) => TextRules.Required(request.Name, Limits.ListName);

    public static ValidationProblem Invalid() =>
        Requests.Invalid(nameof(ListNameRequest.Name), $"Enter a list name of 1 to {Limits.ListName} characters.");
}
