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
    public class PostsController : ControllerBase
    {
        private readonly AppDbContext _context;
        public PostsController(AppDbContext context) => _context = context;

        [HttpGet("all")]
        public async Task<IActionResult> GetAllPosts()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var posts = await _context.Posts
                .Include(p => p.User)
                .Include(p => p.Likes)
                .Include(p => p.Comments).ThenInclude(c => c.User)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            var result = posts.Select(p => new PostDTO
            {
                Id = p.Id,
                Content = p.Content,
                ImageUrl = p.ImageUrl,
                Tags = p.Tags,
                CreatedAt = p.CreatedAt,
                UserId = p.UserId,
                AuthorName = p.User.Name,
                AuthorUsername = p.User.Username,
                AuthorAvatar = p.User.AvatarUrl,
                LikeCount = p.Likes.Count,
                CommentCount = p.Comments.Count,
                IsLiked = p.Likes.Any(l => l.UserId == userId),
                Comments = p.Comments
                    .OrderByDescending(c => c.CreatedAt)
                    .Take(2)
                    .Select(c => new CommentDTO
                    {
                        Id = c.Id,
                        Content = c.Content,
                        CreatedAt = c.CreatedAt,
                        UserId = c.UserId,
                        AuthorName = c.User.Name,
                        AuthorUsername = c.User.Username,
                        AuthorAvatar = c.User.AvatarUrl
                    }).ToList()
            }).ToList();

            return Ok(result);
        }

        [HttpGet]
        public async Task<IActionResult> GetFeed()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var posts = await _context.Posts
                .Include(p => p.User)
                .Include(p => p.Likes)
                .Include(p => p.Comments).ThenInclude(c => c.User)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            var result = posts.Select(p => new PostDTO
            {
                Id = p.Id,
                Content = p.Content,
                ImageUrl = p.ImageUrl,
                Tags = p.Tags,
                CreatedAt = p.CreatedAt,
                UserId = p.UserId,
                AuthorName = p.User.Name,
                AuthorUsername = p.User.Username,
                AuthorAvatar = p.User.AvatarUrl,
                LikeCount = p.Likes.Count,
                CommentCount = p.Comments.Count,
                IsLiked = p.Likes.Any(l => l.UserId == userId),
                Comments = p.Comments
                    .OrderByDescending(c => c.CreatedAt)
                    .Take(2)
                    .Select(c => new CommentDTO
                    {
                        Id = c.Id,
                        Content = c.Content,
                        CreatedAt = c.CreatedAt,
                        UserId = c.UserId,
                        AuthorName = c.User.Name,
                        AuthorUsername = c.User.Username,
                        AuthorAvatar = c.User.AvatarUrl
                    }).ToList()
            }).ToList();

            return Ok(result);
        }

        [HttpGet("trending")]
        public async Task<IActionResult> GetTrending()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var posts = await _context.Posts
                .Include(p => p.User)
                .Include(p => p.Likes)
                .Include(p => p.Comments)
                .OrderByDescending(p => p.Likes.Count)
                .Take(10)
                .ToListAsync();

            var result = posts.Select(p => new PostDTO
            {
                Id = p.Id,
                Content = p.Content,
                ImageUrl = p.ImageUrl,
                Tags = p.Tags,
                CreatedAt = p.CreatedAt,
                UserId = p.UserId,
                AuthorName = p.User.Name,
                AuthorUsername = p.User.Username,
                AuthorAvatar = p.User.AvatarUrl,
                LikeCount = p.Likes.Count,
                CommentCount = p.Comments.Count,
                IsLiked = p.Likes.Any(l => l.UserId == userId)
            }).ToList();

            return Ok(result);
        }

        [HttpGet("user/{username}")]
        public async Task<IActionResult> GetUserPosts(string username)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var posts = await _context.Posts
                .Include(p => p.User)
                .Include(p => p.Likes)
                .Include(p => p.Comments)
                .Where(p => p.User.Username == username)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            var result = posts.Select(p => new PostDTO
            {
                Id = p.Id,
                Content = p.Content,
                ImageUrl = p.ImageUrl,
                Tags = p.Tags,
                CreatedAt = p.CreatedAt,
                UserId = p.UserId,
                AuthorName = p.User.Name,
                AuthorUsername = p.User.Username,
                AuthorAvatar = p.User.AvatarUrl,
                LikeCount = p.Likes.Count,
                CommentCount = p.Comments.Count,
                IsLiked = p.Likes.Any(l => l.UserId == userId)
            }).ToList();

            return Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> CreatePost([FromBody] CreatePostDTO dto)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var post = new Post
            {
                UserId = userId,
                Content = dto.Content,
                ImageUrl = dto.ImageUrl,
                Tags = dto.Tags ?? ""
            };
            _context.Posts.Add(post);
            await _context.SaveChangesAsync();
            var user = await _context.Users.FindAsync(userId);
            return Ok(new PostDTO
            {
                Id = post.Id,
                Content = post.Content,
                ImageUrl = post.ImageUrl,
                Tags = post.Tags,
                CreatedAt = post.CreatedAt,
                UserId = userId,
                AuthorName = user!.Name,
                AuthorUsername = user.Username,
                AuthorAvatar = user.AvatarUrl,
                LikeCount = 0,
                CommentCount = 0,
                IsLiked = false
            });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeletePost(int id)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var post = await _context.Posts.FindAsync(id);
            if (post == null) return NotFound();
            if (post.UserId != userId) return Forbid();
            _context.Posts.Remove(post);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Post deleted" });
        }

        [HttpPost("{id}/like")]
        public async Task<IActionResult> ToggleLike(int id)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var existing = await _context.Likes
                .FirstOrDefaultAsync(l => l.PostId == id && l.UserId == userId);
            if (existing != null)
            {
                _context.Likes.Remove(existing);
                await _context.SaveChangesAsync();
                return Ok(new { liked = false, count = await _context.Likes.CountAsync(l => l.PostId == id) });
            }
            _context.Likes.Add(new Like { PostId = id, UserId = userId });
            var post = await _context.Posts.FindAsync(id);
            if (post != null && post.UserId != userId)
            {
                var liker = await _context.Users.FindAsync(userId);
                _context.Notifications.Add(new Notification
                {
                    UserId = post.UserId,
                    Type = "like",
                    Message = $"{liker!.Name} liked your post",
                    PostId = id,
                    FromUserId = userId
                });
            }
            await _context.SaveChangesAsync();
            return Ok(new { liked = true, count = await _context.Likes.CountAsync(l => l.PostId == id) });
        }

        [HttpPost("{id}/comment")]
        public async Task<IActionResult> AddComment(int id, [FromBody] AddCommentDTO dto)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var comment = new Comment { PostId = id, UserId = userId, Content = dto.Content };
            _context.Comments.Add(comment);
            var post = await _context.Posts.FindAsync(id);
            if (post != null && post.UserId != userId)
            {
                var commenter = await _context.Users.FindAsync(userId);
                _context.Notifications.Add(new Notification
                {
                    UserId = post.UserId,
                    Type = "comment",
                    Message = $"{commenter!.Name} commented on your post",
                    PostId = id,
                    FromUserId = userId
                });
            }
            await _context.SaveChangesAsync();
            var user = await _context.Users.FindAsync(userId);
            return Ok(new CommentDTO
            {
                Id = comment.Id,
                Content = comment.Content,
                CreatedAt = comment.CreatedAt,
                UserId = userId,
                AuthorName = user!.Name,
                AuthorUsername = user.Username,
                AuthorAvatar = user.AvatarUrl
            });
        }

        [HttpGet("{id}/comments")]
        public async Task<IActionResult> GetComments(int id)
        {
            var comments = await _context.Comments
                .Include(c => c.User)
                .Where(c => c.PostId == id)
                .OrderByDescending(c => c.CreatedAt)
                .Select(c => new CommentDTO
                {
                    Id = c.Id,
                    Content = c.Content,
                    CreatedAt = c.CreatedAt,
                    UserId = c.UserId,
                    AuthorName = c.User.Name,
                    AuthorUsername = c.User.Username,
                    AuthorAvatar = c.User.AvatarUrl
                }).ToListAsync();
            return Ok(comments);
        }
    }

    public class PostDTO
    {
        public int Id { get; set; }
        public string Content { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public string? Tags { get; set; }
        public DateTime CreatedAt { get; set; }
        public int UserId { get; set; }
        public string AuthorName { get; set; } = string.Empty;
        public string AuthorUsername { get; set; } = string.Empty;
        public string AuthorAvatar { get; set; } = string.Empty;
        public int LikeCount { get; set; }
        public int CommentCount { get; set; }
        public bool IsLiked { get; set; }
        public List<CommentDTO> Comments { get; set; } = new();
    }

    public class CommentDTO
    {
        public int Id { get; set; }
        public string Content { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public int UserId { get; set; }
        public string AuthorName { get; set; } = string.Empty;
        public string AuthorUsername { get; set; } = string.Empty;
        public string AuthorAvatar { get; set; } = string.Empty;
    }

    public class CreatePostDTO
    {
        public string Content { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public string? Tags { get; set; }
    }

    public class AddCommentDTO
    {
        public string Content { get; set; } = string.Empty;
    }
}