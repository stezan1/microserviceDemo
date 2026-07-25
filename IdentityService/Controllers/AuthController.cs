using IdentityService.Data;
using IdentityService.Models;
using IdentityService.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace IdentityService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly JwtService _jwtService;
        private readonly ApplicationDbContext _context;

        public AuthController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, JwtService jwtService, ApplicationDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _jwtService = jwtService;
            _context = context;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            var user = new ApplicationUser
            {
                UserName = request.Email,
                Email = request.Email
            };
            var result = await _userManager.CreateAsync(user, request.Password);
            if (!result.Succeeded)
            {
                return BadRequest(result.Errors);
            }
            await _userManager.AddToRoleAsync(user, "Customer");

            return Ok(new
            {
                Message = "User created successfully"
            });
        }
        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginRequest request)
        {
            var user = await _userManager.FindByEmailAsync(request.Email);

            if (user == null)
                return Unauthorized();

            var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, false);

            if (!result.Succeeded)
                return Unauthorized();

            var accessToken = await _jwtService.GenerateToken(user);
            var refreshToken = _jwtService.CreateRefreshToken(user);


            _context.RefreshTokens.Add(refreshToken);

            await _context.SaveChangesAsync();
            await _context.SaveChangesAsync();

            return Ok(new
            {
                accessToken,
                refreshToken = refreshToken.Token
            });
        }

        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh(RefreshRequest request)
        {
            var existingToken =
                await _context.RefreshTokens
                .Include(x => x.User)
                .FirstOrDefaultAsync(x =>
                    x.Token == request.RefreshToken);


            if (existingToken == null)
                return Unauthorized();


            if (!existingToken.IsActive)
                return Unauthorized();


            // revoke old token

            existingToken.RevokedAt =
                DateTime.UtcNow;


            var newRefreshToken =
                _jwtService.CreateRefreshToken(
                    existingToken.User);


            existingToken.ReplacedByToken =
                newRefreshToken.Token;


            _context.RefreshTokens.Add(
                newRefreshToken);


            var newAccessToken =
                await _jwtService.GenerateToken(
                    existingToken.User);


            await _context.SaveChangesAsync();


            return Ok(new
            {
                accessToken = newAccessToken,

                refreshToken = newRefreshToken.Token
            });
        }

        [HttpPost("logout-all")]
        public async Task<IActionResult> LogoutAll()
        {
            var userId =
                User.FindFirst(
                    ClaimTypes.NameIdentifier)!
                    .Value;


            var tokens =
                await _context.RefreshTokens
                .Where(x =>
                    x.UserId == userId &&
                    x.RevokedAt == null)
                .ToListAsync();


            foreach (var token in tokens)
            {
                token.RevokedAt =
                    DateTime.UtcNow;
            }


            await _context.SaveChangesAsync();


            return Ok();
        }
    }
}
