# User Story: User Registration Service

**As a** new user,  
**I want to** register an account with my email and password,  
**So that** I can access the system securely.

## Acceptance Criteria

1. **Valid Registration**: Given valid user details (email, matching passwords, first name, last name), the system creates a new user and returns a `UserDto` with a unique ID and `CreatedAt` timestamp.

2. **Email Validation**: The email must be in a valid format (contains `@` and a domain). Empty or invalid emails are rejected with a validation error.

3. **Password Strength**: Password must be at least 8 characters long. Weak passwords (less than 8 chars) are rejected with a validation error.

4. **Password Confirmation**: The `Password` and `ConfirmPassword` fields must match. Mismatched passwords are rejected.

5. **Duplicate Email Prevention**: If a user with the same email already exists, registration fails with an appropriate error message.

6. **Required Fields**: `FirstName` and `LastName` must not be empty. Empty names are rejected with validation errors.

7. **Password Storage**: Passwords must not be stored in plain text. Use a basic hashing mechanism (e.g., SHA256 or similar).

8. **User Retrieval**: Users can be retrieved by their unique ID. Non-existent IDs return an error result.

9. **Email Lookup**: The `IsEmailTaken` method returns `true` if the email is already registered, `false` otherwise.

10. **Date of Birth**: `DateOfBirth` is optional and stored as-is when provided.
