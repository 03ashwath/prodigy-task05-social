using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SocialApp.Data;
using SocialApp.Helpers;
using SocialApp.Models;
using System.Text;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<JwtHelper>();

var jwtSecret = builder.Configuration["Jwt:Secret"]!;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtSecret))
        };
    });

builder.Services.AddAuthorization();

// ✅ THIS IS THE KEY FIX — stops circular reference error
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    });
builder.Services.AddControllers()
    .AddJsonOptions(x =>
    {
        x.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
        x.JsonSerializerOptions.WriteIndented = false;
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var app = builder.Build();

// Seed data
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();

    if (!db.Users.Any())
    {
        var users = new List<User>
        {
            new User { Name="Vikheyath", Username="vikheyath", Email="vik@social.com", Password=BCrypt.Net.BCrypt.HashPassword("vik123"), Bio="Full Stack Developer 🚀", AvatarUrl="https://ui-avatars.com/api/?name=Vikheyath&background=3b82f6&color=fff" },
            new User { Name="Alice Smith", Username="alice", Email="alice@social.com", Password=BCrypt.Net.BCrypt.HashPassword("alice123"), Bio="UI/UX Designer ✨", AvatarUrl="https://ui-avatars.com/api/?name=Alice+Smith&background=ec4899&color=fff" },
            new User { Name="Bob Johnson", Username="bob", Email="bob@social.com", Password=BCrypt.Net.BCrypt.HashPassword("bob123"), Bio="Backend Engineer 💻", AvatarUrl="https://ui-avatars.com/api/?name=Bob+Johnson&background=8b5cf6&color=fff" }
        };
        db.Users.AddRange(users);
        db.SaveChanges();

        var posts = new List<Post>
        {
            new Post { UserId=1, Content="Just completed my Full Stack internship! Built 5 amazing projects 🎉 #coding #fullstack", ImageUrl="https://images.unsplash.com/photo-1498050108023-c5249f4df085?w=600" },
            new Post { UserId=2, Content="Working on a new UI design for a mobile app 🎨 #design #ux", ImageUrl="https://images.unsplash.com/photo-1561070791-2526d30994b5?w=600" },
            new Post { UserId=3, Content="Just deployed my first microservices architecture! 📚 #backend", ImageUrl="" },
            new Post { UserId=1, Content="Beautiful sunset today 🌅 Sometimes you need a break!", ImageUrl="https://images.unsplash.com/photo-1506905925346-21bda4d32df4?w=600" },
            new Post { UserId=2, Content="Coffee + Code = Perfect morning ☕ #developer #coding", ImageUrl="https://images.unsplash.com/photo-1509042239860-f550ce710b93?w=600" }
        };
        db.Posts.AddRange(posts);
        db.SaveChanges();
    }
}

app.UseSwagger();
app.UseSwaggerUI();
app.UseCors("AllowAll");
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();