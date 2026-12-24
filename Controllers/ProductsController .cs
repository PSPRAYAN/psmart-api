using Microsoft.AspNetCore.Mvc;
using PersonalApp.DAL;
using PersonalApp.Model;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Azure.Storage.Blobs;
namespace PersonalApp.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class ProductsController : ControllerBase
    {
     
           private readonly AppDbContext _context;
           private readonly IConfiguration _configuration;
        public ProductsController(AppDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        [HttpPost]
        public async Task<IActionResult> AddProduct(Product product)
        {
            product.Status = "Pending";

            await _context.Products.AddAsync(product);

            await _context.SaveChangesAsync();

            return Ok(product);
        }

        [HttpGet]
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


        [HttpGet("approved/seller/{sellerId}")]
        public async Task<IActionResult> GetApprovedOrdersBySeller(
    int sellerId)
        {
            var approvedProducts =
                await _context.Products
                .Where(x =>
                    x.SellerId == sellerId &&
                    x.Status == "Approved")
                .OrderByDescending(x => x.ProductId)
                .ToListAsync();

            return Ok(approvedProducts);
        }

        [AllowAnonymous]
        [HttpGet("approved")]
        public async Task<IActionResult> GetApprovedProducts(
    int page = 1,
    int pageSize = 10)
        {
            var query =
                _context.Products
                .Include(x => x.ProductImages)
                .Where(x => x.Status == "Approved");

            var totalRecords =
                await query.CountAsync();

            var data =
                await query
                .OrderByDescending(x => x.ProductId)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return Ok(new
            {
                Data = data,
                TotalRecords = totalRecords
            });
        }
        [AllowAnonymous]
        [HttpGet("approvedById")]
        public async Task<IActionResult> GetApprovedProductsById(
   int productId)
        {
            var query =
                _context.Products
                .Include(x => x.ProductImages)
                .Where(x => x.Status == "Approved" && x.ProductId==productId);

            var totalRecords =
                await query.CountAsync();

            var data =
                await query
                .OrderByDescending(x => x.ProductId)
                .ToListAsync();

            return Ok(new
            {
                Data = data,
                TotalRecords = totalRecords
            });
        }
        [HttpGet("seller/{sellerId}")]
        public async Task<IActionResult> GetSellerProducts(
    int sellerId,
    int page = 1,
    int pageSize = 10)
        {
            var query = _context.Products
                .Include(x => x.ProductImages)
                .Where(x => x.SellerId == sellerId && x.Status=="Pending");

            var totalRecords = await query.CountAsync();

            var data = await query
                .OrderByDescending(x => x.ProductId)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return Ok(new
            {
                Data = data,
                TotalRecords = totalRecords
            });
        }
        [HttpGet("search")]
        public async Task<IActionResult> SearchProducts(
     string keyword,
     int page = 1,
     int pageSize = 12)
        {
            var query =
                _context.Products
                .Where(x =>
                    x.Status == "Approved" &&
                    x.ProductName.Contains(keyword));

            var totalRecords =
                await query.CountAsync();

            var products =
                await query
                .OrderByDescending(x => x.ProductId)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return Ok(new
            {
                TotalRecords = totalRecords,
                Page = page,
                PageSize = pageSize,
                Data = products
            });
        }
        [HttpPut("approve/{id}")]
        public async Task<IActionResult> ApproveProduct(
    int id,
    ApproveProductDto dto)
        {
            var product =
                await _context.Products
                .FirstOrDefaultAsync(
                    x => x.ProductId == id);

            if (product == null)
                return NotFound();

            product.ProfitPercentage =
                dto.ProfitPercentage;

            product.SellingPrice =
                product.SellerPrice +
                (
                    product.SellerPrice *
                    dto.ProfitPercentage / 100
                );

            product.DiscountPercentage =
                Math.Round(
                    (
                        (
                            product.MRP -
                            product.SellingPrice
                        )
                        /
                        product.MRP
                    ) * 100,
                    2
                );

            product.Status = "Approved";

            await _context.SaveChangesAsync();

            return Ok(product);
        }
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            var product = await _context.Products
        .Include(x => x.ProductImages)
        .FirstOrDefaultAsync(x => x.ProductId == id);

            if (product == null)
                return NotFound("Product Not Found");

            // Delete Product Images
            if (product.ProductImages != null &&
                product.ProductImages.Any())
            {
                _context.ProductImages.RemoveRange(
                    product.ProductImages);
            }

            // Delete Product
            _context.Products.Remove(product);

            await _context.SaveChangesAsync();

            return Ok("Product Deleted Successfully");
        }

        [HttpPut]
        public async Task<IActionResult> UpdateProduct(Product product)
        {
            var existing =
                await _context.Products
                .FirstOrDefaultAsync(x =>
                    x.ProductId == product.ProductId);

            if (existing == null)
                return NotFound();

            existing.ProductName = product.ProductName;
            existing.Description = product.Description;
            existing.MRP = product.MRP;

            existing.SellerPrice = product.SellerPrice;

            existing.ProfitPercentage = product.ProfitPercentage;

            existing.SellingPrice = product.SellingPrice;

            existing.DiscountPercentage = product.DiscountPercentage;
            existing.Quantity = product.Quantity;
            existing.Status = product.Status;

            await _context.SaveChangesAsync();

            return Ok(existing);
        }
        [HttpPut("update-product")]
        public async Task<IActionResult> UpdateProduct(
       [FromForm] ProductUpdateDto dto)
        {
            try
            {
                var product = await _context.Products
                    .Include(x => x.ProductImages)
                    .FirstOrDefaultAsync(x =>
                        x.ProductId == dto.ProductId);

                if (product == null)
                    return NotFound("Product Not Found");

                product.ProductName = dto.ProductName;
                product.Description = dto.Description;
                product.ProductTypeId = dto.ProductTypeId;
                product.Quantity = dto.Quantity;
                product.MRP = dto.MRP;

                product.SellerPrice = dto.SellerPrice;
                product.DiscountPercentage = 0;
                // Reapprove through admin again
                product.Status = "Pending";
                product.ProfitPercentage = 0;
                //----------------------------------
                // Existing images from UI
                //----------------------------------

                List<string> existingUrls = new();

                if (!string.IsNullOrEmpty(dto.ExistingImages))
                {
                    existingUrls =
                        System.Text.Json.JsonSerializer
                        .Deserialize<List<string>>
                        (dto.ExistingImages)
                        ?? new List<string>();
                }

                //----------------------------------
                // Remove deleted images
                //----------------------------------

                var removeImages = product.ProductImages
                    .Where(x =>
                        !existingUrls.Contains(
                            x.ImageUrl))
                    .ToList();

                if (removeImages.Any())
                {
                    _context.ProductImages
                        .RemoveRange(removeImages);
                }

                //----------------------------------
                // Upload new images
                //----------------------------------

                if (dto.Images != null &&
                    dto.Images.Any())
                {
                    var blobConnection =
                        _configuration["AzureBlobStorage:ConnectionString"];

                    var containerName =
                        _configuration["AzureBlobStorage:Container"];

                    BlobContainerClient container =
                        new BlobContainerClient(
                            blobConnection,
                            containerName);

                    await container
                        .CreateIfNotExistsAsync();

                    int displayOrder =
                        product.ProductImages.Count + 1;

                    foreach (var file in dto.Images)
                    {
                        string fileName =
                            Guid.NewGuid() +
                            Path.GetExtension(
                                file.FileName);

                        BlobClient blob =
                            container.GetBlobClient(
                                fileName);

                        using (var stream =
                            file.OpenReadStream())
                        {
                            await blob.UploadAsync(
                                stream,
                                true);
                        }

                        _context.ProductImages.Add(
                            new ProductImage
                            {
                                ProductId =
                                    product.ProductId,

                                ImageUrl =
                                    blob.Uri.ToString(),

                                DisplayOrder =
                                    displayOrder++,

                                CreatedDate =
                                    DateTime.UtcNow
                            });
                    }
                }

                await _context.SaveChangesAsync();

                return Ok(new
                {
                    Message =
                        "Product Updated Successfully"
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Message = ex.Message,
                    InnerException =
                        ex.InnerException?.Message
                });
            }
        }
        [HttpPost("upload-product")]
        public async Task<IActionResult> UploadProduct(
    [FromForm] ProductCreateDto dto)
        {
            try
            {
                if (dto == null)
                {
                    return BadRequest("DTO is NULL");
                }

                if (dto.Images == null || !dto.Images.Any())
                {
                    return BadRequest("No Images Received");
                }

                var product = new Product
                {
                    ProductName = dto.ProductName,
                    Description = dto.Description,
                    Quantity = dto.Quantity,
                    MRP = dto.MRP,

                    SellerPrice = dto.SellerPrice,

                    ProfitPercentage = 0,

                    SellingPrice = dto.SellerPrice,

                    DiscountPercentage = 0,
                    SellerId = dto.SellerId,
                    ProductTypeId = dto.ProductTypeId,
                    Status = "Pending",
                    CreatedDate = DateTime.UtcNow
                };

                _context.Products.Add(product);

                await _context.SaveChangesAsync();

                var blobConnection =
                    _configuration["AzureBlobStorage:ConnectionString"];

                var containerName =
                    _configuration["AzureBlobStorage:Container"];

                if (string.IsNullOrEmpty(blobConnection))
                {
                    return BadRequest(
                        "Blob Connection String is NULL");
                }

                if (string.IsNullOrEmpty(containerName))
                {
                    return BadRequest(
                        "Container Name is NULL");
                }

                BlobContainerClient container =
                    new BlobContainerClient(
                        blobConnection,
                        containerName);

                await container.CreateIfNotExistsAsync();

                int order = 1;

                foreach (var file in dto.Images.Take(5))
                {
                    string fileName =
                        Guid.NewGuid().ToString() +
                        Path.GetExtension(file.FileName);

                    BlobClient blob =
                        container.GetBlobClient(fileName);

                    using (var stream =
                        file.OpenReadStream())
                    {
                        await blob.UploadAsync(
                            stream,
                            true);
                    }

                    _context.ProductImages.Add(
                        new ProductImage
                        {
                            ProductId = product.ProductId,
                            ImageUrl = blob.Uri.ToString(),
                            DisplayOrder = order++,
                            CreatedDate = DateTime.UtcNow
                        });
                }

                await _context.SaveChangesAsync();

                return Ok(new
                {
                    Message = "Product Added Successfully",
                    ProductId = product.ProductId,
                    ProductTypeId = product.ProductTypeId,
                    ImageCount = dto.Images.Count
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    ErrorMessage = ex.Message,
                    InnerException =
                        ex.InnerException?.Message,
                    StackTrace = ex.StackTrace
                });
            }
        }
        [HttpGet("product-types")]
        [AllowAnonymous]
        public async Task<IActionResult> GetProductTypes()
        {
            var types = await _context.ProductTypes
                .Where(x => x.Status)
                .OrderBy(x => x.DisplayOrder)
                .ToListAsync();

            return Ok(types);
        }
        [HttpGet("approved-by-type/{typeId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetProductsByType(
    int typeId)
        {
            var products = await _context.Products
                .Include(x => x.ProductImages)
                .Where(x =>
                    x.Status == "Approved" &&
                    x.ProductTypeId == typeId)
                .ToListAsync();

            return Ok(products);
        }
        [AllowAnonymous]
        [HttpGet("home-products")]
        public async Task<IActionResult> GetHomeProducts(
         int page = 1,
         int pageSize = 3)
        {
            var categories = await _context.ProductTypes
                .Where(x => x.Status)
                .OrderBy(x => x.DisplayOrder)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var result = new List<object>();

            foreach (var category in categories)
            {
                var products = await _context.Products
                    .Include(x => x.ProductImages)
                    .Where(x =>
                        x.Status == "Approved" &&
                        x.ProductTypeId == category.ProductTypeId)
                    .OrderByDescending(x => x.ProductId)
                    .Take(12)
                    .ToListAsync();

                result.Add(new
                {
                    category.ProductTypeId,
                    category.TypeName,
                    Products = products
                });
            }

            return Ok(result);
        }
        [AllowAnonymous]
        [HttpGet("latest-products")]
        public async Task<IActionResult> GetLatestProducts(
    int page = 1,
    int pageSize = 20)
        {
            var query = _context.Products
                .Include(x => x.ProductImages)
                .Where(x => x.Status == "Approved");

            var totalRecords = await query.CountAsync();

            var products = await query
                .OrderByDescending(x => x.CreatedDate)
                .ThenByDescending(x => x.ProductId)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return Ok(new
            {
                TotalRecords = totalRecords,
                Data = products
            });
        }
        [AllowAnonymous]
        [HttpGet("todays-deals")]
        public async Task<IActionResult> GetTodaysDeals()
        {
            var products = await _context.Products
                .Include(x => x.ProductImages)
               .Where(x =>
    x.Status == "Approved" &&
    x.DiscountPercentage > 0)
.OrderByDescending(
    x => x.DiscountPercentage)
                .ThenByDescending(x => x.CreatedDate)
                .Take(12)
                .ToListAsync();

            return Ok(products);
        }
        [AllowAnonymous]
        [HttpGet("search-suggestions")]
        public async Task<IActionResult> SearchSuggestions(string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword))
                return Ok(new List<string>());

            keyword = keyword.Trim();

            var suggestions = await _context.Products
                .Where(x =>
                    x.Status == "Approved" &&
                    EF.Functions.ILike(x.ProductName, $"%{keyword}%"))
                .OrderBy(x => x.ProductName)
                .Select(x => x.ProductName)
                .Distinct()
                .Take(10)
                .ToListAsync();

            return Ok(suggestions);
        }
        [AllowAnonymous]
        [HttpGet("search-products")]
        public async Task<IActionResult> SearchProducts(string keyword)
        {
            var products = await _context.Products
                .Include(x => x.ProductImages)
                .Where(x =>
                    x.Status == "Approved" &&
                    x.ProductName.Contains(keyword))
                .OrderByDescending(x => x.ProductId)
                .ToListAsync();

            return Ok(products);
        }

    }

}
