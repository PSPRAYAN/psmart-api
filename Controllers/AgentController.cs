using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalApp.DAL;
using PersonalApp.Model;

namespace PersonalApp.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AgentController : ControllerBase
    {
        private readonly AppDbContext _context;

        public AgentController(AppDbContext context)
        {
            _context = context;
        }

        // Agent Login


        // My Orders

        [HttpGet("orders/{agentId}")]
        public async Task<IActionResult> GetOrders(
            int agentId)
        {
            var orders = await _context.AgentOrder
                .Where(x => x.AgentId == agentId)
                .OrderByDescending(x => x.AgentOrderId)
                .ToListAsync();

            return Ok(orders);
        }

        // Pickup

        [HttpPut("pickup/{orderId}")]
        public async Task<IActionResult> PickupOrder(
            int orderId)
        {
            var order = await _context.Orders
                .FirstOrDefaultAsync(x =>
                    x.OrderId == orderId);

            if (order == null)
                return NotFound();

            order.OrderStatus = "Order Picked Up";

            var agentOrder = await _context.AgentOrder
                .FirstOrDefaultAsync(x =>
                    x.OrderId == orderId);

            if (agentOrder != null)
            {
                agentOrder.Status = "Order Picked Up";
                agentOrder.PickupDate = DateTime.Now;
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Order Picked Up Successfully"
            });
        }

        // Processing

        [HttpPut("processing/{orderId}")]
        public async Task<IActionResult> ProcessingOrder(
            int orderId)
        {
            var order = await _context.Orders
                .FirstOrDefaultAsync(x =>
                    x.OrderId == orderId);

            if (order == null)
                return NotFound();

            order.OrderStatus = "Processing";

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Order Processing"
            });
        }

        // Out For Delivery

        [HttpPut("outfordelivery/{orderId}")]
        public async Task<IActionResult> OutForDelivery(
            int orderId)
        {
            var order = await _context.Orders
                .FirstOrDefaultAsync(x =>
                    x.OrderId == orderId);

            if (order == null)
                return NotFound();

            order.OrderStatus = "Out For Delivery";

            var agentOrder = await _context.AgentOrder
                .FirstOrDefaultAsync(x =>
                    x.OrderId == orderId);

            if (agentOrder != null)
            {
                agentOrder.Status = "Out For Delivery";
                agentOrder.OutForDeliveryDate =
                    DateTime.Now;
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Order Out For Delivery"
            });
        }

        // Delivered

        [HttpPut("delivered/{orderId}")]
        public async Task<IActionResult> Delivered(
            int orderId)
        {
            var order = await _context.Orders
                .FirstOrDefaultAsync(x =>
                    x.OrderId == orderId);

            if (order == null)
                return NotFound();

            order.OrderStatus = "Delivered";

            var agentOrder = await _context.AgentOrder
                .FirstOrDefaultAsync(x =>
                    x.OrderId == orderId);

            if (agentOrder != null)
            {
                agentOrder.Status = "Delivered";
                agentOrder.DeliveredDate =
                    DateTime.Now;
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Order Delivered"
            });
        }
        [HttpGet("assigned-orders/{userId}")]
        public async Task<IActionResult> GetAssignedOrders(
    int userId)
        {
            var orders =
                await (
                    from ao in _context.AgentOrder
                    join o in _context.Orders
                        on ao.OrderId equals o.OrderId
                    where ao.AgentId == userId
                    select new
                    {
                        o.OrderId,
                        o.OrderDate,
                        o.TotalAmount,
                        o.DeliveryAddress,
                        o.OrderStatus,
                        ao.Status
                    }
                )
                .OrderByDescending(x => x.OrderId)
                .ToListAsync();

            return Ok(orders);
        }
    }
}