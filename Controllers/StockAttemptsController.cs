using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using PersonalApp.DAL;
using PersonalApp.Model;
using System.Security.Claims;

namespace PersonalApp.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class StockAttemptsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public StockAttemptsController(
            AppDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // CHECK CART STOCK AND RECORD FAILED ATTEMPTS
        // ==========================================

        [HttpPost("check-cart")]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> CheckCart()
        {
            var customerIdText =
                User.FindFirst("userId")?.Value
                ?? User.FindFirst(
                    ClaimTypes.NameIdentifier)?.Value
                ?? User.FindFirst("sub")?.Value;

            if (!int.TryParse(
                customerIdText,
                out int customerId) ||
                customerId <= 0)
            {
                return Unauthorized(new
                {
                    Success = false,
                    Message = "Customer ID missing from token"
                });
            }

            var cartItems = await _context.Carts
                .AsNoTracking()
                .Where(x => x.CustomerId == customerId)
                .ToListAsync();

            if (!cartItems.Any())
            {
                return BadRequest(new
                {
                    Success = false,
                    Message = "Cart is empty"
                });
            }

            if (cartItems.Any(x => x.Quantity <= 0))
            {
                return BadRequest(new
                {
                    Success = false,
                    Message = "Invalid cart quantity"
                });
            }

            var requestedItems = cartItems
                .GroupBy(x => x.ProductId)
                .Select(x => new
                {
                    ProductId = x.Key,
                    Quantity = x.Sum(y => y.Quantity)
                })
                .ToList();

            var productIds = requestedItems
                .Select(x => x.ProductId)
                .ToList();

            var products = await _context.Products
                .AsNoTracking()
                .Where(x => productIds.Contains(x.ProductId))
                .ToDictionaryAsync(x => x.ProductId);

            var stockIssues = new List<object>();

            foreach (var item in requestedItems)
            {
                products.TryGetValue(
                    item.ProductId,
                    out var product);

                int availableQuantity =
                    product == null
                        ? 0
                        : Math.Max(0, product.Quantity);

                if (product == null ||
                    item.Quantity > availableQuantity)
                {
                    string productName =
                        product?.ProductName
                        ?? "Unavailable Product";

                    _context.Set<OutOfStockAttempt>().Add(
                        new OutOfStockAttempt
                        {
                            CustomerId = customerId,
                            ProductId = item.ProductId,
                            ProductName = productName,
                            RequestedQuantity = item.Quantity,
                            AvailableQuantity = availableQuantity,
                            Source = "Checkout",
                            AttemptedAt = DateTime.UtcNow
                        });

                    stockIssues.Add(new
                    {
                        item.ProductId,
                        ProductName = productName,
                        RequestedQuantity = item.Quantity,
                        AvailableQuantity = availableQuantity
                    });
                }
            }

            if (stockIssues.Any())
            {
                await _context.SaveChangesAsync();

                return Conflict(new
                {
                    Success = false,
                    Message =
                        "Some products have insufficient stock. " +
                        "Please update your cart.",
                    Issues = stockIssues
                });
            }

            return Ok(new
            {
                Success = true,
                Message = "Cart stock verified successfully"
            });
        }

        // ==========================================
        // ADMIN: OUT OF STOCK ATTEMPT REPORT
        // ==========================================

        [HttpGet("admin/summary")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetStockAttemptSummary()
        {
            var attempts = await _context
                .Set<OutOfStockAttempt>()
                .AsNoTracking()
                .GroupBy(x => new
                {
                    x.CustomerId,
                    x.ProductId
                })
                .Select(g => new
                {
                    CustomerId = g.Key.CustomerId,
                    ProductId = g.Key.ProductId,

                    ProductName =
                        g.Max(x => x.ProductName),

                    AttemptCount = g.Count(),

                    TotalRequested =
                        g.Sum(x => x.RequestedQuantity),

                    LastAttemptAt =
                        g.Max(x => x.AttemptedAt)
                })
                .OrderByDescending(x => x.AttemptCount)
                .ToListAsync();

            return Ok(attempts);
        }
    }
}