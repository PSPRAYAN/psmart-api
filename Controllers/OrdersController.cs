using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalApp.DAL;
using PersonalApp.Model;

namespace PersonalApp.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OrdersController : ControllerBase
    {
        private readonly AppDbContext _context;

        public OrdersController(AppDbContext context)
        {
            _context = context;
        }

        [HttpPost("place-order/{customerId}")]
        public async Task<IActionResult> PlaceOrder(int customerId)
        {
            var cartItems = await _context.Carts
                .Where(x => x.CustomerId == customerId)
                .ToListAsync();

            if (!cartItems.Any())
            {
                return BadRequest("Cart is Empty");
            }

            decimal grandTotal = 0;

            foreach (var cart in cartItems)
            {
                var product = await _context.Products
                    .FirstOrDefaultAsync(x =>
                        x.ProductId == cart.ProductId);

                if (product != null)
                {
                    grandTotal +=
    product.SellingPrice * cart.Quantity;
                }
            }

            var order = new Order
            {
                CustomerId = customerId,
                OrderDate = DateTime.Now,
                TotalAmount = grandTotal,
                DeliveryAddress = "",
                Status = "Placed",
                OrderStatus = "Order Placed"
            };

            _context.Orders.Add(order);

            await _context.SaveChangesAsync();

            foreach (var cart in cartItems)
            {
                var product = await _context.Products
                    .FirstOrDefaultAsync(x =>
                        x.ProductId == cart.ProductId);

                if (product != null)
                {
                    _context.OrderItems.Add(
     new OrderItem
     {
         OrderId = order.OrderId,

         ProductId = cart.ProductId,

         Quantity = cart.Quantity,

         Price = product.SellingPrice,

         MRP = product.MRP,

         SellingPrice = product.SellingPrice,

         DiscountPercentage =
             product.DiscountPercentage
     });

                }
            }

            _context.Carts.RemoveRange(cartItems);

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Success = true,
                OrderId = order.OrderId,
                TotalAmount = grandTotal,
                Message = "Order Placed Successfully"
            });
        }
        [HttpPut("update-status/{orderId}")]
        public async Task<IActionResult> UpdateOrderStatus(
    int orderId,
    string status)
        {
            var order =
                await _context.Orders
                .FirstOrDefaultAsync(
                    x => x.OrderId == orderId);

            if (order == null)
            {
                return NotFound();
            }

            order.OrderStatus = status;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Order Status Updated"
            });
        }

        [HttpGet("customer/{customerId}")]
        public async Task<IActionResult> GetOrders(
    int customerId)
        {
            var orders = await _context.Orders
                .Where(x => x.CustomerId == customerId)
                .OrderByDescending(x => x.OrderId)
                .ToListAsync();

            return Ok(orders);
        }
        [HttpPost("place-order")]
        public async Task<IActionResult> PlaceOrder(
           [FromBody] PlaceOrderDto dto)
        {
            try
            {
                var cartItems = await _context.Carts
                    .Where(x => x.CustomerId == dto.CustomerId)
                    .ToListAsync();

                if (!cartItems.Any())
                {
                    return BadRequest(new
                    {
                        Success = false,
                        Message = "Cart is empty"
                    });
                }

                decimal grandTotal = 0;

                foreach (var cart in cartItems)
                {
                    var product = await _context.Products
                        .FirstOrDefaultAsync(x =>
                            x.ProductId == cart.ProductId);

                    if (product != null)
                    {
                        grandTotal +=
                            product.SellingPrice * cart.Quantity;
                    }
                }

                var order = new Order
                {
                    CustomerId = dto.CustomerId,
                    OrderDate = DateTime.Now,
                    TotalAmount = grandTotal,
                    DeliveryAddress = dto.DeliveryAddress,
                    Status = "Placed",
                    OrderStatus = "Order Placed"
                };

                _context.Orders.Add(order);

                await _context.SaveChangesAsync();

                foreach (var cart in cartItems)
                {
                    var product = await _context.Products
                        .FirstOrDefaultAsync(x =>
                            x.ProductId == cart.ProductId);

                    if (product != null)
                    {
                        _context.OrderItems.Add(
    new OrderItem
    {
        OrderId = order.OrderId,

        ProductId = cart.ProductId,

        Quantity = cart.Quantity,

        Price = product.SellingPrice,

        MRP = product.MRP,

        SellingPrice = product.SellingPrice,

        DiscountPercentage =
            product.DiscountPercentage
    });

                    }
                }

                await _context.SaveChangesAsync();

                _context.Carts.RemoveRange(cartItems);

                await _context.SaveChangesAsync();

                return Ok(new
                {
                    Success = true,
                    OrderId = order.OrderId,
                    TotalAmount = grandTotal,
                    DeliveryAddress = dto.DeliveryAddress,
                    Message = "Order Placed Successfully"
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Success = false,
                    Message = ex.Message,
                    InnerException = ex.InnerException?.Message
                });
            }
        }

        [HttpGet("details/{customerId}")]
        public async Task<IActionResult> GetOrderDetails(
    int customerId)
        {
            var orders = await _context.Orders
                .Where(x => x.CustomerId == customerId)
                .OrderByDescending(x => x.OrderId)
                .ToListAsync();

            var result = new List<object>();

            foreach (var order in orders)
            {
                var items = new List<object>();

                var orderItems = await _context.OrderItems
                    .Where(x => x.OrderId == order.OrderId)
                    .ToListAsync();

                foreach (var item in orderItems)
                {
                    var product = await _context.Products
                        .Include(x => x.ProductImages)
                        .FirstOrDefaultAsync(x =>
                            x.ProductId == item.ProductId);

                    items.Add(new
                    {
                        item.OrderItemId,

                        item.Quantity,

                        item.Price,

                        MRP = item.MRP,

                        SellingPrice = item.SellingPrice,

                        DiscountPercentage =
          item.DiscountPercentage,

                        Product = product
                    });
                }

                result.Add(new
                {
                    order.OrderId,
                    order.OrderDate,
                    order.TotalAmount,

                    order.Status,

                    order.OrderStatus,

                    order.DeliveryAddress,

                    Items = items
                });
            }

            return Ok(result);
        }
        [HttpGet("all-orders")]
  
        public async Task<IActionResult> GetAllOrders()
        {
            var orders =
                await _context.Orders
                .Where(o =>
                    !_context.AgentOrder
                    .Any(a => a.OrderId == o.OrderId)
                )
                .OrderByDescending(x => x.OrderId)
                .Select(x => new
                {
                    x.OrderId,
                    x.OrderDate,
                    x.TotalAmount,
                    x.DeliveryAddress,
                    x.OrderStatus
                })
                .ToListAsync();

            return Ok(orders);
        }

    }

}