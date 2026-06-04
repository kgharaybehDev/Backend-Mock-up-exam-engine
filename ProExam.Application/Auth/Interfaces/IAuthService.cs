using ProExam.Application.Auth.DTOs;
using ProExam.Application.Common.Models;

namespace ProExam.Application.Auth.Interfaces;

public interface IAuthService
{
    Task<Result<LoginResponseDto>> LoginAsync(LoginRequestDto request);
    Task<Result<RegisterResponseDto>> RegisterAsync(RegisterRequestDto request);
    Task<Result<RefreshTokenResponseDto>> RefreshTokenAsync(RefreshTokenRequestDto request);
    Task<Result> LogoutAsync(Guid userId, LogoutRequestDto request);
    Task<Result<RegisterExpertResponseDto>> RegisterExpertAsync(RegisterExpertRequestDto request, Guid adminUserId);
}
