using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalApp.DAL;

namespace PersonalApp.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CustomerDashboardController : ControllerBase
    {
        private readonly AppDbContext _context;

        public CustomerDashboardController(
            AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("{customerId}")]
        public async Task<IActionResult> GetDashboard(
            int customerId)
        {
            var totalOrders =
                await _context.Orders
                .CountAsync(x =>
                    x.CustomerId == customerId);

            var totalSpent =
                await _context.Orders
                .Where(x =>
                    x.CustomerId == customerId)
                .SumAsync(x =>
                    (decimal?)x.TotalAmount) ?? 0;

            return Ok(new
            {
                TotalOrders = totalOrders,
                TotalSpent = totalSpent,
                TotalSaved = 0,
                RewardPoints = 0,
                WishlistCount = 0,
                OpenQueries = 0
            });
        }
    }
}