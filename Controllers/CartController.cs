using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalApp.DAL;
using PersonalApp.Model;

namespace PersonalApp.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CartController : ControllerBase
    {
        private readonly AppDbContext _context;

        public CartController(
            AppDbContext context)
        {
            _context = context;
        }
        [HttpPost]
        public async Task<IActionResult>
  AddToCart(AddCartDto dto)
        {
            var existing =
                await _context.Carts
                .FirstOrDefaultAsync(x =>

                    x.CustomerId == dto.CustomerId &&

                    x.ProductId == dto.ProductId
                );

            if (existing != null)
            {
                existing.Quantity += 1;
            }
            else
            {
                _context.Carts.Add(
                    new Cart
                    {
                        CustomerId = dto.CustomerId,
                        ProductId = dto.ProductId,
                        Quantity = dto.Quantity,
                        CreatedDate = DateTime.UtcNow
                    });
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Success = true,
                Message = "Added To Cart"
            });
        }

        [HttpGet("customer/{customerId}")]
        public async Task<IActionResult> GetCart(
          int customerId)
        {
            var cart =
                await _context.Carts
                .Where(x => x.CustomerId == customerId)
                .ToListAsync();

            var result = new List<object>();

            foreach (var item in cart)
            {
                var product =
                    await _context.Products
                    .Include(p => p.ProductImages)
                    .FirstOrDefaultAsync(
                        p => p.ProductId ==
                        item.ProductId);

                if (product != null)
                {
                    result.Add(new
                    {
                        item.CartId,
                        item.Quantity,

                        Product = new
                        {
                            product.ProductId,
                            product.ProductName,
                            product.Description,

                            product.MRP,

                            product.SellerPrice,

                            product.SellingPrice,

                            product.ProfitPercentage,

                            product.DiscountPercentage,

                            product.Quantity,

                            ProductImages =
                                product.ProductImages
                                .Select(img => new
                                {
                                    img.ImageId,
                                    img.ImageUrl,
                                    img.DisplayOrder
                                })
                                .ToList()
                        }
                    });
                }
            }

            return Ok(result);
        }
        [HttpGet("count/{customerId}")]
        public async Task<IActionResult>
GetCartCount(int customerId)
        {
            var count =
                await _context.Carts
                .Where(x => x.CustomerId == customerId)
                .SumAsync(x => x.Quantity);

            return Ok(new
            {
                Count = count
            });
        }
        [HttpDelete("{cartId}")]
        public async Task<IActionResult> RemoveCartItem(int cartId)
        {
            var cartItem = await _context.Carts
                .FirstOrDefaultAsync(x => x.CartId == cartId);

            if (cartItem == null)
            {
                return NotFound(new
                {
                    Success = false,
                    Message = "Cart Item Not Found"
                });
            }

            _context.Carts.Remove(cartItem);

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Success = true,
                Message = "Item Removed Successfully"
            });
        }

        [HttpPut("increase/{cartId}")]
        public async Task<IActionResult> IncreaseQuantity(int cartId)
        {
            var cartItem = await _context.Carts
                .FirstOrDefaultAsync(x => x.CartId == cartId);

            if (cartItem == null)
            {
                return NotFound("Cart Item Not Found");
            }

            cartItem.Quantity++;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Success = true,
                Quantity = cartItem.Quantity
            });
        }

        [HttpPut("decrease/{cartId}")]
        public async Task<IActionResult> DecreaseQuantity(int cartId)
        {
            var cartItem = await _context.Carts
                .FirstOrDefaultAsync(x => x.CartId == cartId);

            if (cartItem == null)
            {
                return NotFound("Cart Item Not Found");
            }

            if (cartItem.Quantity > 1)
            {
                cartItem.Quantity--;
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Success = true,
                Quantity = cartItem.Quantity
            });
        }
        [HttpGet("summary/{customerId}")]
        public async Task<IActionResult> GetCartSummary(
         int customerId)
        {
            var cartItems =
                await _context.Carts
                .Include(x => x.Product)
                .Where(x =>
                    x.CustomerId == customerId)
                .ToListAsync();

            var totalItems =
                cartItems.Sum(x => x.Quantity);

            var grandTotal =
    cartItems.Sum(x =>
        x.Quantity *
        x.Product.SellingPrice);

            var mrpTotal =
      cartItems.Sum(x =>
          x.Quantity *
          x.Product.MRP);

            var discount =
                mrpTotal - grandTotal;

            return Ok(new
            {
                TotalItems = totalItems,

                MRPAmount = mrpTotal,

                SubTotal = grandTotal,

                Discount = discount,

                DeliveryCharge = 0,

                FinalAmount = grandTotal
            });
        }
    }
}