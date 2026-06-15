using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using dotnetapp.Configuration;
using dotnetapp.Data;
using dotnetapp.Dtos;
using dotnetapp.Exceptions;
using dotnetapp.Mapping;
using dotnetapp.Models;

namespace dotnetapp.Services
{
    public class UserService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPasswordHasher _hasher;
        private readonly JwtTokenService _jwtTokenService;
        private readonly ILogger<UserService> _logger;

        public UserService(
            ApplicationDbContext context,
            IPasswordHasher hasher,
            JwtTokenService jwtTokenService,
            ILogger<UserService> logger)
        {
            _context = context;
            _hasher = hasher;
            _jwtTokenService = jwtTokenService;
            _logger = logger;
        }

        /// <summary>
        /// Registers a new user, hashing the password via <see cref="IPasswordHasher"/> before
        /// persisting. Throws <see cref="ConflictException"/> if the email is already in use.
        /// </summary>
        public async Task<User> RegisterAsync(UserRegisterRequest request)
        {
            bool emailExists = await _context.Users
                .AnyAsync(u => u.Email == request.Email);

            if (emailExists)
                throw new ConflictException($"A user with email '{request.Email}' already exists.");

            var user = request.ToEntity();
            user.Password = _hasher.Hash(request.Password);

            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            return user;
        }

        /// <summary>
        /// Validates credentials and returns a signed JWT on success.
        /// Throws <see cref="ValidationException"/> when the stored password is not in the
        /// expected BCrypt format (requires password reset) or when verification fails.
        /// </summary>
        public async Task<LoginResponse> LoginAsync(LoginRequest request)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == request.Email);

            if (user is null)
                throw new ValidationException("Invalid email or password.");

            if (!_hasher.LooksLikeHash(user.Password ?? string.Empty))
            {
                _logger.LogError(
                    "Credential-format error for user {Email}: stored password is not in BCrypt hash format.",
                    user.Email);
                throw new ValidationException("Account requires password reset.");
            }

            if (!_hasher.Verify(request.Password, user.Password!))
                throw new ValidationException("Invalid email or password.");

            var token = _jwtTokenService.Issue(user);
            return new LoginResponse
            {
                Token = token,
                ExpiresAtUtc = DateTime.UtcNow.AddMinutes(60),
            };
        }

        /// <summary>Retrieves a user by email address.</summary>
        public async Task<User?> GetUserByEmailAsync(string email)
        {
            return await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
        }

        /// <summary>Retrieves all users.</summary>
        public async Task<List<User>> GetAllUsersAsync()
        {
            return await _context.Users.ToListAsync();
        }

        /// <summary>Retrieves a user by primary key.</summary>
        public async Task<User?> GetUserByIdAsync(long userId)
        {
            return await _context.Users.FindAsync(userId);
        }

        /// <summary>Retrieves a user by username.</summary>
        public async Task<User?> GetUserByUserNameAsync(string username)
        {
            return await _context.Users.FirstOrDefaultAsync(u => u.UserName == username);
        }
    }
}
