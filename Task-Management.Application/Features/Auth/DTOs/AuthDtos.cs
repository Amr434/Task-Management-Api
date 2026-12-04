using Task_Management.Application.Features.Users.DTOs;

namespace Task_Management.Application.Features.Auth.DTOs;

public class LoginRequestDto
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class RefreshRequestDto
{
    public string RefreshToken { get; set; } = string.Empty;
}

public class AuthResponseDto
{
    public string AccessToken { get; set; } = string.Empty;
    public DateTime AccessTokenExpiresAtUtc { get; set; }
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime RefreshTokenExpiresAtUtc { get; set; }
    public bool MustChangePassword { get; set; }
    public UserDto User { get; set; } = null!;
}

public class RegisterUserDto
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public int Role { get; set; } // 0 = Member, 1 = Admin (only the Super Admin can create Admins)
    public int JobTitle { get; set; } // 0 = None, 1 = PMO, 2 = Project Manager, 3 = Software Development Lead, 4 = Software Developer, 5 = AI Developer, 6 = Odoo Implementor
}

public class ChangePasswordDto
{
    public string CurrentPassword { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

// Change password with a code emailed to the signed-in user, for when they
// don't remember their current password.
public class ChangePasswordWithCodeDto
{
    public string Code { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

public class PasswordChangeCodeSentDto
{
    public string Email { get; set; } = string.Empty;
    public int ExpiresInMinutes { get; set; }
    public int ResendAfterSeconds { get; set; }
}

// "Forgot password" on the login page.
public class ForgotPasswordDto
{
    public string Email { get; set; } = string.Empty;
}

// The page opened from the emailed link.
public class ResetPasswordDto
{
    public string Token { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}
