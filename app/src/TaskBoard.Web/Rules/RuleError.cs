namespace TaskBoard.Web.Rules;

public enum RuleFailure
{
    Invalid,
    Forbidden,
    NotFound,
    Conflict,
}

/// <summary>Why something may not be done, in words that can be shown to the user.</summary>
/// <remarks>
/// The classes in this folder hold the rules of the application. They work on objects in memory,
/// with no database and no HTTP, and return null when something is allowed.
/// </remarks>
public sealed record RuleError(RuleFailure Failure, string Message)
{
    public static RuleError Invalid(string message) => new(RuleFailure.Invalid, message);

    public static RuleError Forbidden(string message) => new(RuleFailure.Forbidden, message);

    public static RuleError NotFound(string message) => new(RuleFailure.NotFound, message);

    public static RuleError Conflict(string message) => new(RuleFailure.Conflict, message);
}
