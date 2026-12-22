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
                .Where(x => x.UserId == agentId)
                .OrderByDescending(x => x.AgentOrderId)
                .ToListAsync();

            return Ok(orders);
        }

        // Pickup

        [HttpPut("pickup/{orderId}")]
        public async Task<IActionResult> PickupOrder(
        int orderId)
        {
            var order =
                await _context.Orders
                .FirstOrDefaultAsync(
                    x => x.OrderId == orderId);

            if (order == null)
                return NotFound();

            order.OrderStatus =
                "Order Picked Up";

            var agentOrder =
                await _context.AgentOrder
                .FirstOrDefaultAsync(
                    x => x.OrderId == orderId);

            if (agentOrder != null)
            {
                agentOrder.Status =
                    "Order Picked Up";

                agentOrder.PickupDate =
                    DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Order Picked Up"
            });
        }


        // Delivered
        [HttpGet("assigned-orders/{userId}")]
        public async Task<IActionResult> GetAssignedOrders(
     int userId)
        {
            var orders =
                await (
                    from ao in _context.AgentOrder
                    join o in _context.Orders
                        on ao.OrderId equals o.OrderId
                    where ao.UserId == userId
                    select new
                    {
                        o.OrderId,
                        o.TotalAmount,
                        o.DeliveryAddress,
                        o.OrderStatus
                    }
                ).ToListAsync();

            return Ok(orders);
        }
        [HttpGet("picked-orders/{userId}")]
        public async Task<IActionResult> PickedOrders(
    int userId)
        {
            var data =
                await (
                from ao in _context.AgentOrder
                join o in _context.Orders
                on ao.OrderId equals o.OrderId

                where ao.UserId == userId
                &&
                ao.Status == "Order Picked Up"

                select new
                {
                    o.OrderId,
                    o.TotalAmount,
                    o.DeliveryAddress,
                    o.OrderStatus
                }
                ).ToListAsync();

            return Ok(data);
        }
        [HttpPut("processing/{orderId}")]
        public async Task<IActionResult> Processing(
    int orderId)
        {
            var order =
                await _context.Orders
                .FirstOrDefaultAsync(
                    x => x.OrderId == orderId);

            if (order == null)
                return NotFound();

            order.OrderStatus =
                "Processing";

            var agentOrder =
                await _context.AgentOrder
                .FirstOrDefaultAsync(
                    x => x.OrderId == orderId);

            if (agentOrder != null)
            {
                agentOrder.Status =
                    "Processing";
            }

            await _context.SaveChangesAsync();

            return Ok();
        }
        [HttpPut("out-for-delivery/{orderId}")]
        public async Task<IActionResult>OutForDelivery(int orderId)
        {
            var order =
                await _context.Orders
                .FirstOrDefaultAsync(
                    x => x.OrderId == orderId);

            if (order == null)
                return NotFound();

            order.OrderStatus =
                "Out For Delivery";

            var agentOrder =
                await _context.AgentOrder
                .FirstOrDefaultAsync(
                    x => x.OrderId == orderId);

            if (agentOrder != null)
            {
                agentOrder.Status =
                    "Out For Delivery";

                agentOrder.OutForDeliveryDate =
                    DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            return Ok();
        }
        [HttpPut("delivered/{orderId}")]
        public async Task<IActionResult>Delivered(int orderId)
        {
            var order =
                await _context.Orders
                .FirstOrDefaultAsync(
                    x => x.OrderId == orderId);

            if (order == null)
                return NotFound();

            order.OrderStatus =
                "Delivered";
            order.DeliveredDate=DateTime.UtcNow;

            var agentOrder =
                await _context.AgentOrder
                .FirstOrDefaultAsync(
                    x => x.OrderId == orderId);

            if (agentOrder != null)
            {
                agentOrder.Status =
                    "Delivered";

                agentOrder.DeliveredDate =
                    DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            return Ok();
        }
        [HttpGet("processing-orders/{userId}")]
        public async Task<IActionResult>ProcessingOrders(int userId)
        {
            var orders =
                await (
                from ao in _context.AgentOrder
                join o in _context.Orders
                on ao.OrderId equals o.OrderId

                where ao.UserId == userId
                &&
                ao.Status == "Processing"

                select new
                {
                    o.OrderId,
                    o.TotalAmount,
                    o.DeliveryAddress,
                    o.OrderStatus
                }
                ).ToListAsync();

            return Ok(orders);
        }
        [HttpGet("delivery-orders/{userId}")]
        public async Task<IActionResult>DeliveryOrders(int userId)
        {
            var orders =
                await (
                from ao in _context.AgentOrder
                join o in _context.Orders
                on ao.OrderId equals o.OrderId

                where ao.UserId == userId
                &&
                ao.Status == "Out For Delivery"

                select new
                {
                    o.OrderId,
                    o.TotalAmount,
                    o.DeliveryAddress,
                    o.OrderStatus
                }
                ).ToListAsync();

            return Ok(orders);
        }
        [HttpGet("agents")]
        public async Task<IActionResult> GetAgents()
        {
            var agents =
                await (
                from u in _context.Users
                join d in _context.DeliveryAgent
                on u.UserId equals d.UserId
                where u.Role == "Agent"
                select new
                {
                    u.UserId,
                    u.UserName,
                    d.Area
                }
                ).ToListAsync();

            return Ok(agents);
        }
        [HttpPost("assign-order")]
        public async Task<IActionResult> AssignOrder(
    int orderId,
    int userId)
        {
            var exists =
                await _context.AgentOrder
                .AnyAsync(x =>
                    x.OrderId == orderId);

            if (exists)
            {
                return BadRequest(
                    "Order already assigned"
                );
            }

            var agentOrder =
                new AgentOrder
                {
                    OrderId = orderId,
                    UserId = userId,
                    AssignedDate = DateTime.UtcNow,
                    Status = "Assigned"
                };

            _context.AgentOrder
                .Add(agentOrder);

            var order =
                await _context.Orders
                .FirstOrDefaultAsync(
                    x => x.OrderId == orderId);

            if (order != null)
            {
                order.OrderStatus =
                    "Assigned";
            }

            await _context.SaveChangesAsync();

            return Ok(
                "Assigned Successfully"
            );
        }
    }
}