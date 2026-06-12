using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SocialApp.Data;
using SocialApp.Helpers;
using SocialApp.Models;
using System.Security.Claims;

namespace SocialApp.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly JwtHelper _jwt;

        public AuthController(AppDbContext context, JwtHelper jwt)
        {
            _context = context;
            _jwt = jwt;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterDTO dto)
        {
            if (await _context.Users.AnyAsync(u => u.Email == dto.Email))
                return BadRequest(new { message = "Email already registered" });

            if (await _context.Users.AnyAsync(u => u.Username == dto.Username))
                return BadRequest(new { message = "Username already taken" });

            var user = new User
            {
                Name = dto.Name,
                Email = dto.Email,
                Username = dto.Username.ToLower(),
                Password = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                Bio = dto.Bio ?? "",
                AvatarUrl = $"https://ui-avatars.com/api/?name={Uri.EscapeDataString(dto.Name)}&background=3b82f6&color=fff"
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                user.Id,
                user.Name,
                user.Email,
                user.Username,
                user.Bio,
                user.AvatarUrl,
                token = _jwt.GenerateToken(user)
            });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDTO dto)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == dto.Email);

            if (user == null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.Password))
                return Unauthorized(new { message = "Invalid email or password" });

            return Ok(new
            {
                user.Id,
                user.Name,
                user.Email,
                user.Username,
                user.Bio,
                user.AvatarUrl,
                token = _jwt.GenerateToken(user)
            });
        }

        [HttpGet("profile")]
        [Authorize]
        public async Task<IActionResult> GetProfile()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var user = await _context.Users
                .Include(u => u.Posts)
                .Include(u => u.Followers)
                .Include(u => u.Following)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null) return NotFound();

            return Ok(new
            {
                user.Id,
                user.Name,
                user.Email,
                user.Username,
                user.Bio,
                user.AvatarUrl,
                PostCount = user.Posts.Count,
                FollowerCount = user.Followers.Count,
                FollowingCount = user.Following.Count
            });
        }

        [HttpGet("users")]
        [Authorize]
        public async Task<IActionResult> GetUsers()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var users = await _context.Users
                .Where(u => u.Id != userId)
                .Select(u => new
                {
                    u.Id,
                    u.Name,
                    u.Username,
                    u.Bio,
                    u.AvatarUrl,
                    FollowerCount = u.Followers.Count,
                    IsFollowing = u.Followers.Any(f => f.FollowerId == userId)
                })
                .ToListAsync();
            return Ok(users);
        }

        [HttpGet("user/{username}")]
        [Authorize]
        public async Task<IActionResult> GetUserByUsername(string username)
        {
            var myId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var user = await _context.Users
                .Include(u => u.Posts).ThenInclude(p => p.Likes)
                .Include(u => u.Posts).ThenInclude(p => p.Comments)
                .Include(u => u.Followers)
                .Include(u => u.Following)
                .FirstOrDefaultAsync(u => u.Username == username);

            if (user == null) return NotFound();

            return Ok(new
            {
                user.Id,
                user.Name,
                user.Username,
                user.Bio,
                user.AvatarUrl,
                user.CreatedAt,
                PostCount = user.Posts.Count,
                FollowerCount = user.Followers.Count,
                FollowingCount = user.Following.Count,
                IsFollowing = user.Followers.Any(f => f.FollowerId == myId),
                IsMe = user.Id == myId
            });
        }

        [HttpPut("profile")]
        [Authorize]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileDTO dto)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var user = await _context.Users.FindAsync(userId);
            if (user == null) return NotFound();

            user.Name = dto.Name ?? user.Name;
            user.Bio = dto.Bio ?? user.Bio;
            user.AvatarUrl = dto.AvatarUrl ?? user.AvatarUrl;
            user.CoverUrl = dto.CoverUrl ?? user.CoverUrl;

            await _context.SaveChangesAsync();
            return Ok(new { user.Id, user.Name, user.Username, user.Bio, user.AvatarUrl, user.CoverUrl });
        }
    }

    public class RegisterDTO
    {
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string? Bio { get; set; }
    }

    public class LoginDTO
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class UpdateProfileDTO
    {
        public string? Name { get; set; }
        public string? Bio { get; set; }
        public string? AvatarUrl { get; set; }
        public string? CoverUrl { get; set; }
    }
}
