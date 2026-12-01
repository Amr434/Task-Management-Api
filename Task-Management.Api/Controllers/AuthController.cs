using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Task_Management.Application.Features.Auth.Commands;
using Task_Management.Application.Features.Auth.DTOs;
using Task_Management.Application.Features.Auth.Queries;
using Task_Management.Application.Features.Users.DTOs;

namespace Task_Management.Api.Controllers;

public class AuthController : BaseApiController
{
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login(LoginRequestDto dto)
    {
        var result = await Mediator.Send(new LoginCommand(dto));
        // 401 (not the default 400) so the frontend interceptor can react uniformly.
        if (result.IsFailure) return Unauthorized(result.Error);
        return Ok(result.Value);
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponseDto>> Refresh(RefreshRequestDto dto)
    {
        var result = await Mediator.Send(new RefreshTokenCommand(dto.RefreshToken));
        if (result.IsFailure) return Unauthorized(result.Error);
        return Ok(result.Value);
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<ActionResult> Logout(RefreshRequestDto dto)
    {
        await Mediator.Send(new LogoutCommand(dto.RefreshToken));
        return Ok();
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> Me()
    {
        var result = await Mediator.Send(new GetCurrentUserQuery(CurrentUserId));
        return HandleResult(result);
    }

    [Authorize(Roles = "Admin,SuperAdmin")]
    [HttpPost("register")]
    public async Task<ActionResult<UserDto>> Register(RegisterUserDto dto)
    {
        var result = await Mediator.Send(new RegisterUserCommand(dto, CurrentUserId));
        return HandleResult(result);
    }

    // "Forgot password" on the login page. Always answers OK, so it never
    // reveals whether an email belongs to an account.
    [AllowAnonymous]
    [HttpPost("forgot-password")]
    public async Task<ActionResult> ForgotPassword(ForgotPasswordDto dto)
    {
        await Mediator.Send(new ForgotPasswordCommand(dto.Email));
        return Ok();
    }

    // Sets a new password using the token from the emailed link.
    [AllowAnonymous]
    [HttpPost("reset-password")]
    public async Task<ActionResult> ResetPassword(ResetPasswordDto dto)
    {
        var result = await Mediator.Send(new ResetPasswordCommand(dto.Token, dto.NewPassword));
        if (result.IsFailure) return BadRequest(result.Error);
        return Ok();
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<ActionResult> ChangePassword(ChangePasswordDto dto)
    {
        var result = await Mediator.Send(new ChangePasswordCommand(CurrentUserId, dto));
        if (result.IsFailure) return BadRequest(result.Error);
        return Ok();
    }

    // Don't remember the current password: email a 6-digit code to the signed-in user...
    [Authorize]
    [HttpPost("change-password/send-code")]
    public async Task<ActionResult<PasswordChangeCodeSentDto>> SendPasswordChangeCode()
    {
        var result = await Mediator.Send(new SendPasswordChangeCodeCommand(CurrentUserId));
        if (result.IsFailure)
        {
            return result.Error.Code == "Auth.CodeCooldown"
                ? StatusCode(StatusCodes.Status429TooManyRequests, result.Error)
                : BadRequest(result.Error);
        }
        return Ok(result.Value);
    }

    // ...then set the new password with that code.
    [Authorize]
    [HttpPost("change-password/with-code")]
    public async Task<ActionResult> ChangePasswordWithCode(ChangePasswordWithCodeDto dto)
    {
        var result = await Mediator.Send(new ChangePasswordWithCodeCommand(CurrentUserId, dto));
        if (result.IsFailure) return BadRequest(result.Error);
        return Ok();
    }

}
