using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HotelWebApi.Models;
using HotelWebApi.Dtos;
using HotelWebApi.Helpers;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Authorization;
using System.Text.Json;
using HotelWebApi.Dtos.ClientUserLogin;
using HotelWebApi.Dtos.Purchase;
using HotelWebApi.UserModels;
using Azure;

namespace HotelWebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ClientUsersController : ControllerBase
    {
        private readonly FrankiesHotelContext _context;
        private readonly IConfiguration _configuration;

        public ClientUsersController(FrankiesHotelContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        [HttpPost("signup")]
        public async Task<ActionResult<ClientUserResponseDto>> Signup(ClientUserSignupDto dto)
        {
            try
            {
                if (await _context.ClientUsers.AnyAsync(u => u.Email == dto.Email))
                {
                    return BadRequest(new { message = "Email already exists" });
                }

                var clientUser = new ClientUser
                {
                    Name = dto.Name,
                    Email = dto.Email,
                    Phone = dto.Phone,
                    PasswordHash = PasswordHasher.hashPassword(dto.Password)
                };

                _context.ClientUsers.Add(clientUser);
                await _context.SaveChangesAsync();

                var token = GenerateJwtToken(clientUser);
                var response = new ClientUserResponseDto
                {
                    Id = clientUser.Id, // Include Id
                    Name = clientUser.Name,
                    Email = clientUser.Email,
                    Phone = clientUser.Phone,
                    Token = token
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = $"Signup failed: {ex.Message}" });
            }
        }

        [HttpPost("login")]
        public async Task<ActionResult<ClientUserResponseDto>> Login(ClientUserLoginDto dto)
        {
            try
            {
                var clientUser = await _context.ClientUsers.FirstOrDefaultAsync(u => u.Email == dto.Email);
                if (clientUser == null || clientUser.PasswordHash != PasswordHasher.hashPassword(dto.Password))
                {
                    return BadRequest(new { message = "Invalid email or password" });
                }

                var token = GenerateJwtToken(clientUser);
                var response = new ClientUserResponseDto
                {
                    Id = clientUser.Id, // Include Id
                    Name = clientUser.Name,
                    Email = clientUser.Email,
                    Phone = clientUser.Phone,
                    Token = token
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = $"Login failed: {ex.Message}" });
            }
        }

        //[Authorize]
        [HttpPost("purchase")]
        public async Task<ActionResult> Purchase(PurchaseRequestDto request)
        {
            try
            {
                //var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                //if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
                //{
                //    return Unauthorized(new { message = "Invalid token" });
                //}

                // Verify ClientUserId from payload matches JWT
                //if (request.ClientUserId != userId)
                //{
                //    return BadRequest(new { message = "ClientUserId does not match authenticated user" });
                //}

                //var clientUser = await _context.ClientUsers.FindAsync(request.ClientUserId);
                //if (clientUser == null)
                //{
                //    return Unauthorized(new { message = "User not found" });
                //}

                // Validate items
                if (request.Items == null || !request.Items.Any())
                {
                    return BadRequest(new { message = "No items provided" });
                }

                foreach (var item in request.Items)
                {
                    var book = await _context.Rooms.FindAsync(item.BookId);
                    if (book == null)
                    {
                        return BadRequest(new { message = $"Book with ID {item.BookId} not found" });
                    }
                    if (item.Quantity <= 0)
                    {
                        return BadRequest(new { message = $"Invalid quantity for book ID {item.BookId}" });
                    }
                    if (item.Price <= 0)
                    {
                        return BadRequest(new { message = $"Invalid price for book ID {item.BookId}" });
                    }
                }

                var transaction = new Transaction
                {
                    ClientUserId = request.ClientUserId,
                    PaymentMethod = request.PaymentMethod,
                    PaymentDetails = JsonSerializer.Serialize(request.PaymentDetails),
                    TotalAmount = request.Items.Sum(i => i.Price * i.Quantity),
                    TransactionDate = DateTime.UtcNow,
                    Purchases = request.Items.Select(i => new Purchase
                    {
                        ClientUserId = request.ClientUserId,
                        RoomId = i.BookId,
                        Quantity = i.Quantity,
                        Price = i.Price,
                        PurchaseDate = DateTime.UtcNow
                    }).ToList()
                };

                _context.Transactions.Add(transaction);
                await _context.SaveChangesAsync();

                return Ok(new { message = "Purchase completed successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = $"Purchase failed: {ex.Message}" });
            }
        }

        // Recommendations endpoint
        [HttpGet("recommendations")]
        public async Task<ActionResult<List<BookRecommendationDto>>> GetRecommendations([FromQuery] int? clientUserId)
        {
            try
            {
                var recommendations = new List<BookRecommendationDto>();
                string url = $"{Request.Scheme}://{Request.Host}/";
                // Prod: var url = $"{Request.Scheme}://{Request.Host}/2i-api/";

                if (clientUserId.HasValue)
                {
                    // Validate user exists
                    var userExists = await _context.ClientUsers.AnyAsync(u => u.Id == clientUserId);
                    if (!userExists)
                    {
                        return BadRequest(new { message = "Invalid ClientUserId" });
                    }

                    // Log for debugging
                    Console.WriteLine($"Processing recommendations for ClientUserId: {clientUserId}");

                    // Get top 2 RoomTypes based on recent purchases (last 6 months)
                    var topRoomTypes = await _context.Purchases
                        .Where(p => p.ClientUserId == clientUserId && p.PurchaseDate >= DateTime.UtcNow.AddMonths(-6))
                        .Join(_context.Rooms.Include(r => r.Type),
                            p => p.RoomId,
                            r => r.Id,
                            (p, r) => new { Purchase = p, Room = r })
                        .GroupBy(x => x.Room.TypeId)
                        .Select(g => new
                        {
                            RoomTypeId = g.Key,
                            PurchaseCount = g.Sum(x => x.Purchase.Quantity),
                            RecentPurchase = g.Max(x => x.Purchase.PurchaseDate)
                        })
                        .OrderByDescending(x => x.PurchaseCount)
                        .ThenByDescending(x => x.RecentPurchase)
                        .Take(2)
                        .Select(x => x.RoomTypeId)
                        .ToListAsync();

                    // Log RoomTypes found
                    Console.WriteLine($"Top RoomTypes for ClientUserId {clientUserId}: {string.Join(", ", topRoomTypes)}");

                    if (topRoomTypes.Any())
                    {
                        // Fetch books from top RoomTypes, then randomize client-side
                        recommendations = await _context.Rooms
                            .Include(r => r.Type)
                            .Where(r => topRoomTypes.Contains(r.TypeId) && r.IsActive == true)
                            .Select(r => new BookRecommendationDto
                            {
                                Id = r.Id,
                                Name = r.Name,
                                RoomTypeName = r.Type != null ? r.Type.Name : "Unknown",
                                Price = r.Price,
                                Image = r.Image// != null ? url + r.Image : url + "placeholder.jpg",
                               // TypeId = r.TypeId
                            })
                            .ToListAsync(); // Fetch to memory

                        // Group by TypeId and take up to 4 per category, then shuffle
                        recommendations = recommendations
                            .GroupBy(r => r.RoomTypeName)
                            .SelectMany(g => g.OrderBy(_ => Guid.NewGuid()).Take(4))
                            .Take(8)
                            .OrderBy(_ => Guid.NewGuid())
                            .ToList();
                    }
                }

                // Fallback for invalid/no clientUserId or no purchase history
                if (!recommendations.Any())
                {
                    // Log fallback scenario
                    Console.WriteLine($"Using fallback recommendations for ClientUserId: {clientUserId ?? -1}");

                    recommendations = await _context.Purchases
                        .GroupBy(p => p.RoomId)
                        .Select(g => new
                        {
                            RoomId = g.Key,
                            TotalQuantity = g.Sum(p => p.Quantity),
                            MostRecent = g.Max(p => p.PurchaseDate)
                        })
                        .OrderByDescending(g => g.TotalQuantity)
                        .ThenByDescending(g => g.MostRecent)
                        .Take(20) // Larger pool for variety
                        .Join(_context.Rooms.Include(r => r.Type).Where(r => r.IsActive == true),
                            g => g.RoomId,
                            r => r.Id,
                            (g, r) => new BookRecommendationDto
                            {
                                Id = r.Id,
                                Name = r.Name,
                                RoomTypeName = r.Type != null ? r.Type.Name : "Unknown",
                                Price = r.Price,
                                Image = r.Image// != null ? url + r.Image : url + "placeholder.jpg"
                            })
                        .OrderBy(x => Guid.NewGuid()) // Randomize results
                        .Take(8)
                        .ToListAsync();
                }
                foreach (var dataType in recommendations)
                {
                    dataType.Image = url + dataType.Image;
                }
                // Log recommendations
                Console.WriteLine($"Generated {recommendations.Count} recommendations: {string.Join(", ", recommendations.Select(r => r.Name))}");

                return Ok(recommendations);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetRecommendations: {ex.Message}");
                return StatusCode(500, new { message = $"Failed to fetch recommendations: {ex.Message}" });
            }
        }

        [HttpGet("purchaseHistory")]
        public async Task<ActionResult<IEnumerable<PurchaseHistoryDto>>> GetPurchaseHistory(int clientUserId)
        {
            try
            {
                string url = $"{Request.Scheme}://{Request.Host}/";
                // Prod: var url = $"{Request.Scheme}://{Request.Host}/2i-api/";

                var purchases = await _context.Purchases
                    .Where(p => p.ClientUserId == clientUserId)
                    .Join(_context.Rooms,
                        p => p.RoomId,
                        r => r.Id,
                        (p, r) => new { Purchase = p, Room = r })
                    .Join(_context.RoomTypes,
                        x => x.Room.TypeId,
                        rt => rt.Id,
                        (x, rt) => new PurchaseHistoryDto
                        {
                            PurchaseId = x.Purchase.Id ?? 0,
                            PurchaseDate = x.Purchase.PurchaseDate ?? DateTime.Now,
                            BookId = x.Purchase.RoomId ?? 0,
                            BookName = x.Room.Name ?? "Unknown",
                            RoomTypeName = rt.Name ?? "Unknown",
                            Quantity = x.Purchase.Quantity ?? 1,
                            Price = x.Purchase.Price ?? 0,
                            Image = x.Room.Image ?? "placeholder.jpg"
                        })
                    .OrderByDescending(dto => dto.PurchaseDate)
                    .ToListAsync();
                foreach (var dataType in purchases)
                {
                    dataType.Image = url + dataType.Image;
                }
                return Ok(purchases);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

    private string GenerateJwtToken(ClientUser clientUser)
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, clientUser.Id.ToString()),
                new Claim(ClaimTypes.Name, clientUser.Name),
                new Claim(ClaimTypes.Email, clientUser.Email)
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.Now.AddDays(1),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}