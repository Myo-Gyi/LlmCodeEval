using LlmCodeEval.Contracts.Shared;

namespace LlmCodeEval.Contracts.Scenarios.S01_UserRegistration;

public record RegisterUserRequest(
    string Email,
    string Password,
    string ConfirmPassword,
    string FirstName,
    string LastName,
    DateTime? DateOfBirth
);

public record UserDto(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    DateTime? DateOfBirth,
    DateTime CreatedAt
);

public interface IUserRegistrationService
{
    /// <summary>
    /// Registers a new user. Validates input, checks for duplicate email,
    /// hashes the password, and returns the created user.
    /// </summary>
    Result<UserDto> RegisterUser(RegisterUserRequest request);

    /// <summary>
    /// Retrieves a user by their unique identifier.
    /// </summary>
    Result<UserDto> GetUserById(Guid userId);

    /// <summary>
    /// Checks if an email address is already registered.
    /// </summary>
    bool IsEmailTaken(string email);
}
