# User Story: Authentication Service

**As a** user,  
**I want to** securely sign up, log in, and manage my session,  
**So that** my account is protected and I can access role-based features.

## Acceptance Criteria

1. **Registration**: Users register with email, password, and display name. Default role is "User". Returns `UserInfo` with a unique user ID and `CreatedAt` timestamp.

2. **Password Policy**: Password must be at least 8 characters with at least one uppercase letter, one lowercase letter, one digit, and one special character. Invalid passwords are rejected.

3. **Duplicate Prevention**: Registering with an already-used email returns an error.

4. **Login**: Valid email + password returns a `TokenResponse` with an access token, refresh token, expiration time, and the user's roles.

5. **Access Token**: The access token is a non-empty string (simulate JWT). It expires in 15 minutes from the login time.

6. **Refresh Token**: The refresh token is a non-empty unique string. It expires in 7 days.

7. **Token Refresh**: A valid refresh token can be exchanged for new access + refresh tokens. The old refresh token is invalidated (token rotation).

8. **Token Revocation**: The `RevokeToken` method invalidates a refresh token (e.g., for logout). Using a revoked token for refresh fails.

9. **Token Validation**: `ValidateToken` accepts an access token and returns the associated `UserInfo`. Expired or invalid tokens return an error.

10. **Role Assignment**: The `AssignRole` method adds a role to a user. Valid roles are "User", "Admin", "Manager". Assigning an invalid role or duplicate role returns an error.

11. **Wrong Credentials**: Login with incorrect password returns an error.
