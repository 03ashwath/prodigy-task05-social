using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SocialApp.Data;
using SocialApp.Models;
using System.Security.Claims;

namespace SocialApp.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class FollowsController : ControllerBase
    {
        private readonly AppDbContext _context;
        public FollowsController(AppDbContext context) => _context = context;

        [HttpPost("{userId}")]
        public async Task<IActionResult> ToggleFollow(int userId)
        {
            var myId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            if (myId == userId) return BadRequest(new { message = "Cannot follow yourself" });

            var existing = await _context.Follows
                .FirstOrDefaultAsync(f => f.FollowerId == myId && f.FollowingId == userId);

            if (existing != null)
            {
                _context.Follows.Remove(existing);
                await _context.SaveChangesAsync();
                return Ok(new { following = false });
            }

            _context.Follows.Add(new Follow { FollowerId = myId, FollowingId = userId });

            var me = await _context.Users.FindAsync(myId);
            _context.Notifications.Add(new Notification
            {
                UserId = userId,
                Type = "follow",
                Message = $"{me!.Name} started following you",
                FromUserId = myId
            });

            await _context.SaveChangesAsync();
            return Ok(new { following = true });
        }

        [HttpGet("followers/{userId}")]
        public async Task<IActionResult> GetFollowers(int userId)
        {
            var myId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var followers = await _context.Follows
                .Include(f => f.Follower)
                .Where(f => f.FollowingId == userId)
                .Select(f => new
                {
                    f.Follower.Id,
                    f.Follower.Name,
                    f.Follower.Username,
                    f.Follower.AvatarUrl,
                    IsFollowing = _context.Follows.Any(x => x.FollowerId == myId && x.FollowingId == f.FollowerId)
                })
                .ToListAsync();
            return Ok(followers);
        }

        [HttpGet("following/{userId}")]
        public async Task<IActionResult> GetFollowing(int userId)
        {
            var myId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var following = await _context.Follows
                .Include(f => f.Following)
                .Where(f => f.FollowerId == userId)
                .Select(f => new
                {
                    f.Following.Id,
                    f.Following.Name,
                    f.Following.Username,
                    f.Following.AvatarUrl,
                    IsFollowing = _context.Follows.Any(x => x.FollowerId == myId && x.FollowingId == f.FollowingId)
                })
                .ToListAsync();
            return Ok(following);
        }
    }
}