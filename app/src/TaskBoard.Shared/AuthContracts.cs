using System.ComponentModel.DataAnnotations;

namespace TaskBoard.Shared;

public sealed record LoginRequest([Required] string Email, [Required] string Password);

/// <summary>The signed-in user.</summary>
public sealed record CurrentUser(Guid Id, string Email, string DisplayName);
