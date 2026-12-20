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
                OrderDate = DateTime.UtcNow,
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
                    OrderDate = DateTime.UtcNow,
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

                decimal totalMRP = 0;
                decimal totalSaved = 0;

                foreach (var item in orderItems)
                {
                    var product = await _context.Products
                        .Include(x => x.ProductImages)
                        .FirstOrDefaultAsync(x =>
                            x.ProductId == item.ProductId);

                    decimal itemMRP =
                        item.MRP * item.Quantity;

                    decimal itemTotal =
                        item.SellingPrice * item.Quantity;

                    decimal itemSaved = Math.Max(
                        0m,
                        item.MRP - item.SellingPrice
                    ) * item.Quantity;

                    totalMRP += itemMRP;
                    totalSaved += itemSaved;

                    items.Add(new
                    {
                        item.OrderItemId,
                        item.Quantity,
                        item.Price,

                        item.MRP,
                        item.SellingPrice,
                        item.DiscountPercentage,

                        ItemMRP = itemMRP,
                        ItemTotal = itemTotal,
                        ItemSaved = itemSaved,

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

                    MRPAmount = totalMRP,

                    TotalSaved = totalSaved,

                    Items = items
                });
            }

            return Ok(result);
        }
        [HttpGet("all-orders")]
        public async Task<IActionResult> GetAllOrders()
        {
            var orders = await _context.Orders

                // Keep existing unassigned-order filter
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
                    x.OrderStatus,

                    // Total MRP of all products
                    MRPAmount = _context.OrderItems
                        .Where(i => i.OrderId == x.OrderId)
                        .Sum(i => (decimal?)(
                            i.MRP * i.Quantity
                        )) ?? 0m,

                    // Total customer savings
                    TotalSaved = _context.OrderItems
                        .Where(i => i.OrderId == x.OrderId)
                        .Sum(i => (decimal?)(
                            (
                                i.MRP > i.SellingPrice
                                    ? i.MRP - i.SellingPrice
                                    : 0m
                            ) * i.Quantity
                        )) ?? 0m

                })
                .ToListAsync();

            return Ok(orders);
        }
        // =======================================
        // GET CUSTOMER TOTAL MONEY SAVED
        // =======================================

        [HttpGet("customer-savings/{customerId}")]
        public async Task<IActionResult>
            GetCustomerTotalSavings(int customerId)
        {
            try
            {
                var orderItems = await (
                    from item in _context.OrderItems

                    join order in _context.Orders
                        on item.OrderId equals order.OrderId

                    where order.CustomerId == customerId

                    select new
                    {
                        item.MRP,
                        item.SellingPrice,
                        item.Quantity
                    }
                ).ToListAsync();

                decimal totalSaved = orderItems.Sum(x =>
                    Math.Max(
                        0m,
                        x.MRP - x.SellingPrice
                    ) * x.Quantity
                );

                return Ok(new
                {
                    TotalSaved = totalSaved
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Message = "Unable to calculate savings"
                });
            }
        }
        // =============================================
        // PS MART FASHION PRODUCTS BY PRODUCT TYPE ID
        // =============================================

        [HttpGet("fashion-categories")]
        public async Task<IActionResult>
        GetFashionCategories()
        {
            var fashionId = await _context.ProductTypes
                .Where(x =>
                    x.TypeName == "Fashion" &&
                    x.Status)
                .Select(x => x.ProductTypeId)
                .FirstOrDefaultAsync();

            if (fashionId == 0)
            {
                return NotFound(new
                {
                    Message = "Fashion category not found"
                });
            }

            var categories = await _context.ProductTypes
                .Where(x =>
                    x.Status &&
                    (
                        x.ProductTypeId == fashionId ||
                        x.ParentProductTypeId == fashionId
                    ))
                .OrderBy(x => x.DisplayOrder)
                .ThenBy(x => x.TypeName)
                .Select(x => new
                {
                    x.ProductTypeId,
                    x.TypeName,
                    x.Status,
                    x.DisplayOrder
                })
                .ToListAsync();

            return Ok(categories);
        }
        // =============================================
        // GET FASHION PRODUCTS BY PRODUCT TYPE ID
        // =============================================

        [HttpGet("fashion-products")]
        public async Task<IActionResult> GetFashionProducts(
            int productTypeId,
            int page = 1,
            int pageSize = 20)
        {
            try
            {
                // VALIDATE PRODUCT TYPE ID

                if (productTypeId <= 0)
                {
                    return BadRequest(new
                    {
                        Success = false,
                        Message = "Valid ProductTypeId is required"
                    });
                }

                // PAGINATION VALIDATION

                page = Math.Max(1, page);

                pageSize = Math.Clamp(pageSize, 1, 50);


                // =====================================
                // CHECK SELECTED PRODUCT TYPE
                // =====================================

                var productType = await _context.ProductTypes
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x =>
                        x.ProductTypeId == productTypeId &&
                        x.Status
                    );

                if (productType == null)
                {
                    return NotFound(new
                    {
                        Success = false,
                        Message = "Product Type Not Found"
                    });
                }


                // =====================================
                // GET SELECTED CATEGORY AND CHILDREN
                // =====================================

                var categoryIds = await _context.ProductTypes
                    .AsNoTracking()
                    .Where(x =>
                        x.Status &&
                        (
                            x.ProductTypeId == productTypeId ||
                            x.ParentProductTypeId == productTypeId
                        )
                    )
                    .Select(x => x.ProductTypeId)
                    .ToListAsync();


                // =====================================
                // GET APPROVED PRODUCTS
                // =====================================

                var query = _context.Products
                    .AsNoTracking()
                    .Where(p =>
                        p.Status == "Approved" &&
                        categoryIds.Contains(p.ProductTypeId)
                    );


                // =====================================
                // GET TOTAL PRODUCT COUNT
                // =====================================

                var totalRecords =
                    await query.CountAsync();


                // =====================================
                // GET PAGINATED PRODUCTS
                // =====================================

                var products = await query
                    .OrderByDescending(p => p.ProductId)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(p => new
                    {
                        // PRODUCT DETAILS

                        p.ProductId,
                        p.ProductName,
                        p.Description,
                        p.ProductTypeId,
                        p.Quantity,

                        // CUSTOMER PRICING

                        p.MRP,
                        p.SellingPrice,
                        p.DiscountPercentage,

                        // PRIMARY IMAGE

                        ImageUrl = p.ProductImages
                            .OrderBy(i => i.DisplayOrder)
                            .Select(i => i.ImageUrl)
                            .FirstOrDefault(),

                        // PRODUCT GALLERY

                        ProductImages = p.ProductImages
                            .OrderBy(i => i.DisplayOrder)
                            .Select(i => new
                            {
                                i.ImageUrl,
                                i.DisplayOrder
                            })
                            .ToList()
                    })
                    .ToListAsync();


                // =====================================
                // RETURN RESPONSE
                // =====================================

                return Ok(new
                {
                    Success = true,

                    ProductTypeId = productTypeId,

                    TypeName = productType.TypeName,

                    Page = page,

                    PageSize = pageSize,

                    TotalRecords = totalRecords,

                    TotalPages = (int)Math.Ceiling(
                        totalRecords / (double)pageSize
                    ),

                    Data = products
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    "Fashion Products Error: " + ex.Message
                );

                return StatusCode(500, new
                {
                    Success = false,
                    Message = "Unable to load Fashion Products"
                });
            }
        }
    }

    }