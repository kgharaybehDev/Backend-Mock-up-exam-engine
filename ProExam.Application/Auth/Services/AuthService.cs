using ProExam.Application.Auth.DTOs;
using ProExam.Application.Auth.Interfaces;
using ProExam.Application.Common.Interfaces;
using ProExam.Application.Common.Models;
using ProExam.Domain.Entities;
using ProExam.Domain.Enums;
using ProExam.Domain.Interfaces.Repositories;

namespace ProExam.Application.Auth.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly ICandidateRepository _candidateRepository;
    private readonly IExpertRepository _expertRepository;
    private readonly IDateTimeService _dateTimeService;
    private readonly ITokenService _tokenService;

    public AuthService(IUserRepository userRepository, ICandidateRepository candidateRepository, IExpertRepository expertRepository, IDateTimeService dateTimeService, ITokenService tokenService)
    {
        _userRepository = userRepository;
        _candidateRepository = candidateRepository;
        _expertRepository = expertRepository;
        _dateTimeService = dateTimeService;
        _tokenService = tokenService;
    }

    public async Task<Result<LoginResponseDto>> LoginAsync(LoginRequestDto request)
    {
        var user = await _userRepository.GetByEmailAsync(request.Email);
        if (user is null)
            return Result.Failure<LoginResponseDto>("Invalid email or password.");

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return Result.Failure<LoginResponseDto>("Invalid email or password.");

        if (user.AccountStatus == AccountStatus.Disabled)
            return Result.Failure<LoginResponseDto>("Your account has been disabled. Please contact support.");

        if (user.AccountStatus == AccountStatus.Suspended)
            return Result.Failure<LoginResponseDto>("Your account has been suspended. Please contact support.");

        user.LastLogin = _dateTimeService.UtcNow;
        _userRepository.Update(user);
        await _userRepository.SaveChangesAsync();

        var roleName = user.RoleId switch
        {
            1 => "Admin",
            2 => "Expert",
            3 => "Candidate",
            _ => "Unknown"
        };

        var (accessToken, refreshToken) = _tokenService.GenerateTokens(user.Id, user.Email, user.FirstName, roleName);

        return Result.Success(new LoginResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresIn = 900,
            TokenType = "Bearer",
            User = new LoginUserDto
            {
                UserId = user.Id,
                Email = user.Email,
                FirstName = user.FirstName,
                Role = roleName
            }
        });
    }

    public async Task<Result<RegisterResponseDto>> RegisterAsync(RegisterRequestDto request)
    {
        var existingUser = await _userRepository.GetByEmailAsync(request.Email);
        if (existingUser is not null)
            return Result.Failure<RegisterResponseDto>("An account with this email address already exists.");

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = request.Email.ToLowerInvariant(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            FirstName = request.FirstName,
            LastName = request.LastName,
            RoleId = (int)UserRole.Candidate,
            AccountStatus = AccountStatus.Active,
            CreatedAt = _dateTimeService.UtcNow
        };

        await _userRepository.AddAsync(user);
        await _userRepository.SaveChangesAsync();

        var candidate = new Candidate
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Specialization = request.Specialization,
            CertificationTarget = request.CertificationTarget,
            Country = request.Country ?? string.Empty,
            CreatedAt = _dateTimeService.UtcNow
        };
        await _candidateRepository.AddAsync(candidate);
        await _candidateRepository.SaveChangesAsync();

        return Result.Success(new RegisterResponseDto
        {
            UserId = user.Id,
            CandidateId = candidate.Id,
            Email = user.Email,
            FirstName = user.FirstName,
            Role = "Candidate"
        });
    }

    public Task<Result<RefreshTokenResponseDto>> RefreshTokenAsync(RefreshTokenRequestDto request)
    {
        return Task.FromResult(Result.Failure<RefreshTokenResponseDto>("Refresh token functionality not yet implemented."));
    }

    public Task<Result> LogoutAsync(Guid userId, LogoutRequestDto request)
    {
        return Task.FromResult(Result.Success());
    }

    public async Task<Result<RegisterExpertResponseDto>> RegisterExpertAsync(RegisterExpertRequestDto request, Guid adminUserId)
    {
        var existingUser = await _userRepository.GetByEmailAsync(request.Email);
        if (existingUser is not null)
            return Result.Failure<RegisterExpertResponseDto>("An account with this email address already exists.");

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = request.Email.ToLowerInvariant(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            FirstName = request.FirstName,
            LastName = request.LastName,
            RoleId = (int)UserRole.Expert,
            AccountStatus = AccountStatus.Active,
            CreatedAt = _dateTimeService.UtcNow
        };

        await _userRepository.AddAsync(user);
        await _userRepository.SaveChangesAsync();

        var expert = new Expert
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            ExpertiseAreas = request.ExpertiseAreas,
            Qualifications = request.Qualifications,
            IsVerified = false,
            CreatedAt = _dateTimeService.UtcNow
        };
        await _expertRepository.AddAsync(expert);
        await _expertRepository.SaveChangesAsync();

        return Result.Success(new RegisterExpertResponseDto
        {
            UserId = user.Id,
            ExpertId = expert.Id,
            Email = user.Email,
            IsVerified = false
        });
    }
}
