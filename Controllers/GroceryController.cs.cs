using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalApp.DAL;

namespace PersonalApp.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class GroceryController : ControllerBase
    {
        private readonly AppDbContext _context;

        public GroceryController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetGroceryData()
        {
            var categories = await _context.ProductTypes
                .Where(x =>
                    x.TypeName == "Home needs" ||
                    x.TypeName == "Rice Grains" ||
                    x.TypeName == "Dry Fruits Masalas" ||
                    x.TypeName == "Dairy" ||
                    x.TypeName == "Snacks" ||
                    x.TypeName == "Vegetables" ||
                    x.TypeName == "Beverages")
                .OrderBy(x => x.DisplayOrder)
                .ToListAsync();

            var result = new List<object>();

            foreach (var category in categories)
            {
                var products = await _context.Products
                    .Include(x => x.ProductImages)
                    .Where(x =>
                        x.ProductTypeId ==
                        category.ProductTypeId &&
                        x.Status == "Approved")
                    .OrderByDescending(x => x.CreatedDate)
                    .Take(10)
                    .ToListAsync();

                result.Add(new
                {
                    CategoryId = category.ProductTypeId,
                    CategoryName = category.TypeName,

                    Products = products.Select(p => new
                    {
                        p.ProductId,

                        p.ProductName,

                        p.Description,

                        p.MRP,

                        p.SellerPrice,

                        p.SellingPrice,

                        p.DiscountPercentage,

                        p.Quantity,
                        ImageUrl =
                        p.ProductImages.Any()
                        ? p.ProductImages.First().ImageUrl
                        : ""
                    })
                });
            }

            return Ok(result);
        }
        [HttpGet("categories")]
        public async Task<IActionResult> GetCategories()
        {
            var categories = await _context.ProductTypes
                .AsNoTracking()
                .Where(x =>
                    x.Status &&
                    (
                        x.ParentProductTypeId == 7 ||
                        x.ProductTypeId == 7 ||
                        x.TypeName == "Home needs" ||
                        x.TypeName == "Rice Grains" ||
                        x.TypeName == "Dry Fruits Masalas" ||
                        x.TypeName == "Dairy" ||
                        x.TypeName == "Snacks" ||
                        x.TypeName == "Vegetables" ||
                        x.TypeName == "Beverages"
                    ))
                .OrderBy(x => x.DisplayOrder)
                .ThenBy(x => x.TypeName)
                .Select(x => new
                {
                    x.ProductTypeId,
                    x.TypeName,
                    x.Status,
                    x.DisplayOrder,
                    x.ParentProductTypeId,
                    x.ImageUrl
                })
                .ToListAsync();

            return Ok(categories);
        }

        [HttpGet("topdeals")]
        public async Task<IActionResult> GetTopDeals(
int page = 1,
int pageSize = 20)
        {
            var products = await _context.Products
                .Include(x => x.ProductImages)
               .Where(x =>
    x.Status == "Approved" &&
    x.DiscountPercentage > 0)

.OrderByDescending(
    x => x.DiscountPercentage)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new
                {
                    x.ProductId,

                    x.ProductName,

                    x.MRP,

                    x.SellingPrice,

                    x.DiscountPercentage,

                    x.Quantity,

                    ImageUrl = x.ProductImages
                        .Select(i => i.ImageUrl)
                        .FirstOrDefault()
                })
                .ToListAsync();

            return Ok(products);
        }
        [HttpGet("products")]
        public async Task<IActionResult> GetProducts(
   int page = 1,
   int pageSize = 12,
   int? productTypeId = null,
   string? status = null)

        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var query = _context.Products
                .Include(x => x.ProductImages)
                .AsQueryable();

            if (productTypeId.HasValue && productTypeId.Value > 0)
                query = query.Where(x => x.ProductTypeId == productTypeId.Value);

            if (!string.IsNullOrWhiteSpace(status) && status != "All")
                query = query.Where(x => x.Status == status);

            var totalRecords = await query.CountAsync();

            var products = await query
                .OrderByDescending(x => x.ProductId)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return Ok(new
            {
                Data = products,
                TotalRecords = totalRecords,
                Page = page,
                PageSize = pageSize
            });
        }

    }
}