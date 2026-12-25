using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalApp.DAL;
using PersonalApp.Model;
using PersonalApp.Services;

namespace PersonalApp.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OrdersController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ISmsService _smsService;
        public OrdersController(AppDbContext context, ISmsService smsService)
        {
            _context = context;
            _smsService = smsService;
        }

        [HttpPost("place-order/{customerId}")]
        public async Task<IActionResult> PlaceOrder(int customerId)
        {
            return await PlaceOrderInternal(
                customerId,
                ""
            );
        }

        [HttpPut("update-status/{orderId}")]
        public async Task<IActionResult> UpdateOrderStatus(
            int orderId,
            [FromQuery] string status)
        {
            if (string.IsNullOrWhiteSpace(status))
                return BadRequest("Status is required.");

            string cleanedStatus = status.Trim();

            var order = await _context.Orders
                .FirstOrDefaultAsync(x => x.OrderId == orderId);

            if (order == null)
                return NotFound("Order not found.");

            order.OrderStatus = cleanedStatus;

            if (cleanedStatus.Contains(
                "Delivered",
                StringComparison.OrdinalIgnoreCase))
            {
                order.DeliveredDate ??= DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            // Best-effort transaction SMS after DB save
            await TrySendOrderSmsAsync(
                order.CustomerId,
                order.OrderId,
                order.OrderStatus,
                order.TotalAmount);

            return Ok(new
            {
                Message = "Order status updated successfully",
                order.OrderId,
                order.OrderStatus,
                order.DeliveredDate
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
            if (dto == null)
            {
                return BadRequest(new
                {
                    Success = false,
                    Message = "Invalid order request"
                });
            }

            return await PlaceOrderInternal(
                dto.CustomerId,
                dto.DeliveryAddress
            );
        }
        private async Task<IActionResult> PlaceOrderInternal(
            int customerId,
            string deliveryAddress)
        {
            if (customerId <= 0)
            {
                return BadRequest(new
                {
                    Success = false,
                    Message = "Invalid customer"
                });
            }

            // Use one transaction for stock, order and cart changes.
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            Order order;
            decimal grandTotal = 0;
            bool isCommitted = false;

            try
            {
                var cartItems = await _context.Carts
                    .Where(c => c.CustomerId == customerId)
                    .ToListAsync();

                if (!cartItems.Any())
                {
                    return BadRequest(new
                    {
                        Success = false,
                        Message = "Cart is empty"
                    });
                }

                // Validate all quantities.
                if (cartItems.Any(c => c.Quantity <= 0))
                {
                    return BadRequest(new
                    {
                        Success = false,
                        Message = "Invalid cart quantity"
                    });
                }

                // Combine quantities if a product appears more than once.
                var requestedItems = cartItems
                    .GroupBy(c => c.ProductId)
                    .Select(g => new
                    {
                        ProductId = g.Key,
                        Quantity = g.Sum(c => c.Quantity)
                    })
                    .OrderBy(x => x.ProductId)
                    .ToList();

                var productIds = requestedItems
                    .Select(x => x.ProductId)
                    .ToList();

                // Read current database product information.
                var products = await _context.Products
                    .AsNoTracking()
                    .Where(p => productIds.Contains(p.ProductId))
                    .ToListAsync();

                if (products.Count != requestedItems.Count)
                {
                    return BadRequest(new
                    {
                        Success = false,
                        Message = "One or more products are unavailable"
                    });
                }

                var productMap = products.ToDictionary(p => p.ProductId);

                foreach (var item in requestedItems)
                {
                    var product = productMap[item.ProductId];

                    if (product.Quantity < item.Quantity)
                    {
                        return BadRequest(new
                        {
                            Success = false,
                            Message =
                                $"Only {product.Quantity} items available for " +
                                product.ProductName
                        });
                    }

                    grandTotal += product.SellingPrice * item.Quantity;
                }

                // Atomically reduce stock only if sufficient quantity remains.
                foreach (var item in requestedItems)
                {
                    int updatedRows = await _context.Products
                        .Where(p =>
                            p.ProductId == item.ProductId &&
                            p.Quantity >= item.Quantity)
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(
                                p => p.Quantity,
                                p => p.Quantity - item.Quantity
                            ));

                    if (updatedRows != 1)
                    {
                        await transaction.RollbackAsync();

                        return BadRequest(new
                        {
                            Success = false,
                            Message =
                                "Stock changed while placing your order. " +
                                "Please review your cart."
                        });
                    }
                }

                // Create order.
                order = new Order
                {
                    CustomerId = customerId,
                    OrderDate = DateTime.UtcNow,
                    TotalAmount = grandTotal,
                    DeliveryAddress = deliveryAddress ?? "",
                    Status = "Placed",
                    OrderStatus = "Order Placed"
                };

                _context.Orders.Add(order);

                await _context.SaveChangesAsync();

                // Create order items with pricing snapshots.
                foreach (var item in requestedItems)
                {
                    var product = productMap[item.ProductId];

                    _context.OrderItems.Add(new OrderItem
                    {
                        OrderId = order.OrderId,
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        Price = product.SellingPrice,
                        MRP = product.MRP,
                        SellingPrice = product.SellingPrice,
                        DiscountPercentage = product.DiscountPercentage
                    });
                }

                // Clear purchased cart items.
                _context.Carts.RemoveRange(cartItems);

                await _context.SaveChangesAsync();

                // Confirm every operation together.
                await transaction.CommitAsync();
                isCommitted = true;
            }
            catch (Exception ex)
            {
                if (!isCommitted)
                {
                    await transaction.RollbackAsync();
                }

                Console.WriteLine(
                    "PlaceOrder Error: " + ex.Message
                );

                return StatusCode(500, new
                {
                    Success = false,
                    Message = "Unable to place order. Please try again."
                });
            }

            // Best-effort transaction SMS strictly after commit
            await TrySendOrderSmsAsync(
                customerId,
                order.OrderId,
                order.OrderStatus,
                grandTotal);

            return Ok(new
            {
                Success = true,
                OrderId = order.OrderId,
                TotalAmount = grandTotal,
                DeliveryAddress = order.DeliveryAddress,
                Message = "Order Placed Successfully"
            });
        }

        private async Task TrySendOrderSmsAsync(
     int customerId,
     int orderId,
     string status,
     decimal? amount = null)
        {
            try
            {
                var customerMobile = await _context.Users
                    .AsNoTracking()
                    .Where(u => u.UserId == customerId)
                    .Select(u => u.Mobile)
                    .FirstOrDefaultAsync();

                if (!string.IsNullOrWhiteSpace(customerMobile))
                {
                    await _smsService.SendOrderSmsAsync(
                        customerMobile,
                        orderId,
                        status,
                        amount);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Order SMS Error (OrderId={orderId}): {ex.Message}");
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
                    order.DeliveredDate,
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
        public async Task<IActionResult> GetFashionCategories()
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
                    x.DisplayOrder,
                    x.ImageUrl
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
        [HttpPut("{orderId}/packing")]
        public async Task<IActionResult> UpdatePackingAndDeliveryDate(
    int orderId,
    [FromBody] UpdateOrderPackingDto dto)
        {
            var order = await _context.Orders.FirstOrDefaultAsync(x => x.OrderId == orderId);
            if (order == null) return NotFound("Order not found.");

            order.OrderStatus = string.IsNullOrWhiteSpace(dto.OrderStatus) ? "Processing" : dto.OrderStatus.Trim();
            order.ExpectedDeliveryDate = DateTime.SpecifyKind(dto.ExpectedDeliveryDate, DateTimeKind.Utc);

            await _context.SaveChangesAsync();

            await TrySendOrderSmsAsync(order.CustomerId, order.OrderId, order.OrderStatus, order.TotalAmount);

            return Ok(new
            {
                Message = "Packing status and expected delivery date updated.",
                order.OrderId,
                order.OrderStatus,
                order.ExpectedDeliveryDate
            });
        }

    }

}