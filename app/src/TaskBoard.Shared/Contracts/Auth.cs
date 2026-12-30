namespace TaskBoard.Shared.Contracts;

public record LoginRequest(string Email, string Password);

public record UserDto(Guid Id, string Name, string Email);
