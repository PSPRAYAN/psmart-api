using Microsoft.AspNetCore.Mvc;
using PersonalApp.DAL;
using PersonalApp.Model;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Azure.Storage.Blobs;
using System.Text.RegularExpressions;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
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
        [HttpGet("todays-deals")]
        [AllowAnonymous]
        public async Task<IActionResult> GetTodaysDeals()
        {
            const int todayDealsTypeId = 11;

            var deals = await _context.Products
                .AsNoTracking()
                .Include(p => p.ProductImages.OrderBy(i => i.DisplayOrder))
                .Where(p => p.Status == "Approved" &&
                           (p.ProductTypeId == todayDealsTypeId || p.DiscountPercentage > 0))
                .OrderByDescending(p => p.ProductTypeId == todayDealsTypeId)
                .ThenByDescending(p => p.DiscountPercentage)
                .ThenByDescending(p => p.ProductId)
                .Take(12)
                .ToListAsync();

            return Ok(deals);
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


        [HttpGet("bulk-upload-template")]
        public async Task<IActionResult> DownloadBulkUploadTemplate()
        {
            using var workbook = new XLWorkbook();

            // =========================================
            // SHEET 1: PRODUCTS TEMPLATE
            // =========================================
            var ws = workbook.Worksheets.Add("Products");

            // Mandatory columns FIRST, Optional columns LAST
            var headers = new[]
            {
        new { Name = "ProductCode*",      IsMandatory = true },
        new { Name = "ProductName*",      IsMandatory = true },
        new { Name = "ProductTypeId*",    IsMandatory = true },
        new { Name = "MRP*",              IsMandatory = true },
        new { Name = "SellerPrice*",      IsMandatory = true },
        new { Name = "Quantity*",         IsMandatory = true },
        new { Name = "SourcePlatform*",   IsMandatory = true },
        new { Name = "SourceUrl*",        IsMandatory = true },
        // Optional / Not Mandatory columns LAST
        new { Name = "Description",       IsMandatory = false },
        new { Name = "SellerId",          IsMandatory = false }
    };

            for (int col = 0; col < headers.Length; col++)
            {
                var cell = ws.Cell(1, col + 1);
                cell.Value = headers[col].Name;
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Fill.BackgroundColor = headers[col].IsMandatory
                    ? XLColor.FromHtml("#1D4ED8") // Blue = Mandatory
                    : XLColor.FromHtml("#475569"); // Slate Gray = Optional
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            }

            // Sample Row 2: Amazon example
            ws.Cell(2, 1).Value = "B09CDPVT3J";
            ws.Cell(2, 2).Value = "APNIMARKET Ganesha Idol";
            ws.Cell(2, 3).Value = 1;
            ws.Cell(2, 4).Value = 1299;
            ws.Cell(2, 5).Value = 799;
            ws.Cell(2, 6).Value = 10;
            ws.Cell(2, 7).Value = "Amazon";
            ws.Cell(2, 8).Value = "https://www.amazon.in/dp/B09CDPVT3J";
            ws.Cell(2, 9).Value = "Decorative Vinayaka idol for home";
            ws.Cell(2, 10).Value = 1;

            // Sample Row 3: Flipkart example
            ws.Cell(3, 1).Value = "MOBGTAGPAQNVFZZY";
            ws.Cell(3, 2).Value = "Sample Flipkart Product";
            ws.Cell(3, 3).Value = 2;
            ws.Cell(3, 4).Value = 999;
            ws.Cell(3, 5).Value = 650;
            ws.Cell(3, 6).Value = 5;
            ws.Cell(3, 7).Value = "Flipkart";
            ws.Cell(3, 8).Value = "https://www.flipkart.com/p/itm?pid=MOBGTAGPAQNVFZZY";
            ws.Cell(3, 9).Value = "Optional description here";
            ws.Cell(3, 10).Value = 1;

            // Light hint styling for sample rows
            ws.Range(2, 1, 3, headers.Length).Style.Font.Italic = true;
            ws.Range(2, 1, 3, headers.Length).Style.Font.FontColor = XLColor.FromHtml("#64748B");

            // Dropdown validation for SourcePlatform (Column G)
            var platformValidation = ws.Range(2, 7, 500, 7).CreateDataValidation();
            platformValidation.List("\"Amazon,Flipkart,Other\"", true);

            ws.Columns().AdjustToContents();
            ws.SheetView.FreezeRows(1);

            // =========================================
            // SHEET 2: PRODUCT TYPES REFERENCE
            // =========================================
            var typesSheet = workbook.Worksheets.Add("ProductTypes_Reference");
            typesSheet.Cell(1, 1).Value = "ProductTypeId";
            typesSheet.Cell(1, 2).Value = "TypeName";
            typesSheet.Range(1, 1, 1, 2).Style.Font.Bold = true;
            typesSheet.Range(1, 1, 1, 2).Style.Fill.BackgroundColor = XLColor.FromHtml("#E2E8F0");

            var productTypes = await _context.ProductTypes
                .AsNoTracking()
                .Where(x => x.Status)
                .OrderBy(x => x.DisplayOrder)
                .Select(x => new { x.ProductTypeId, x.TypeName })
                .ToListAsync();

            for (int i = 0; i < productTypes.Count; i++)
            {
                typesSheet.Cell(i + 2, 1).Value = productTypes[i].ProductTypeId;
                typesSheet.Cell(i + 2, 2).Value = productTypes[i].TypeName;
            }

            typesSheet.Columns().AdjustToContents();

            // Return as downloadable .xlsx
            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            var content = stream.ToArray();

            return File(
                content,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "PSMart_BulkUpload_Template.xlsx"
            );
        }

        [HttpPost("bulk-upload")]
        [RequestSizeLimit(104_857_600)] // 100 MB for Excel + folder images
        public async Task<IActionResult> BulkUploadProducts([FromForm] BulkProductUploadDto dto)
        {
            if (dto?.ExcelFile == null || dto.ExcelFile.Length == 0)
                return BadRequest("Excel file (.xlsx) is required.");

            var blobConnection = _configuration["AzureBlobStorage:ConnectionString"];
            var containerName = _configuration["AzureBlobStorage:Container"];
            if (string.IsNullOrWhiteSpace(blobConnection) || string.IsNullOrWhiteSpace(containerName))
                return BadRequest("Azure Blob Storage configuration is missing.");

            var validTypeIdList = await _context.ProductTypes
                .AsNoTracking()
                .Select(t => t.ProductTypeId)
                .ToListAsync();
            var validTypeIds = new HashSet<int>(validTypeIdList);

            // Map uploaded images by SKU prefix before '_' (e.g., B09CDPVT3J.jpg or B09CDPVT3J_1.jpg)
            var imageMap = (dto.Images ?? new List<IFormFile>())
                .Where(f => f.Length > 0)
                .Select(f =>
                {
                    var baseName = Path.GetFileNameWithoutExtension(f.FileName).Trim();
                    var skuKey = baseName.Split('_')[0].ToUpperInvariant();
                    return new { SkuKey = skuKey, File = f };
                })
                .GroupBy(x => x.SkuKey)
                .ToDictionary(g => g.Key, g => g.Select(x => x.File).Take(5).ToList());

            var container = new BlobContainerClient(blobConnection, containerName);
            await container.CreateIfNotExistsAsync();

            var insertedProducts = new List<object>();
            var skippedRows = new List<object>();

            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                using var stream = dto.ExcelFile.OpenReadStream();
                using var workbook = new XLWorkbook(stream);
                var worksheet = workbook.Worksheets.FirstOrDefault();

                if (worksheet == null)
                    return BadRequest("Excel worksheet not found.");

                var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 1;

                for (int row = 2; row <= lastRow; row++)
                {
                    var productCode = worksheet.Cell(row, 1).GetFormattedString().Trim().ToUpperInvariant();
                    var productName = worksheet.Cell(row, 2).GetFormattedString().Trim();

                    // Skip completely blank rows
                    if (string.IsNullOrWhiteSpace(productCode) && string.IsNullOrWhiteSpace(productName))
                        continue;

                    var typeIdOk = TryReadInt(worksheet.Cell(row, 3), out int productTypeId, out string rawTypeId);
                    var mrpOk = TryReadDecimal(worksheet.Cell(row, 4), out decimal mrp);
                    var sellerPriceOk = TryReadDecimal(worksheet.Cell(row, 5), out decimal sellerPrice);
                    var qtyOk = TryReadInt(worksheet.Cell(row, 6), out int quantity, out _);
                    var platform = worksheet.Cell(row, 7).GetFormattedString().Trim();
                    var rawUrl = worksheet.Cell(row, 8).GetFormattedString().Trim();
                    var description = worksheet.Cell(row, 9).GetFormattedString().Trim();
                    var sellerIdOk = TryReadInt(worksheet.Cell(row, 10), out int sellerId, out _);

                    if (string.IsNullOrWhiteSpace(productCode) || string.IsNullOrWhiteSpace(productName))
                    {
                        skippedRows.Add(new
                        {
                            Row = row,
                            ProductCode = productCode,
                            Reason = "ProductCode or ProductName is missing."
                        });
                        continue;
                    }

                    if (!typeIdOk || !validTypeIds.Contains(productTypeId))
                    {
                        skippedRows.Add(new
                        {
                            Row = row,
                            ProductCode = productCode,
                            RawProductTypeId = rawTypeId,
                            Reason = $"Invalid ProductTypeId ('{rawTypeId}')."
                        });
                        continue;
                    }

                    if (!mrpOk || !sellerPriceOk || !qtyOk || sellerPrice <= 0 || quantity < 0)
                    {
                        skippedRows.Add(new
                        {
                            Row = row,
                            ProductCode = productCode,
                            Reason = "Invalid MRP, SellerPrice, or Quantity."
                        });
                        continue;
                    }

                    var (normalizedPlatform, sourceId, cleanUrl) =
                        NormalizeMarketplaceUrl(platform, rawUrl, productCode);

                    var product = new Product
                    {
                        ProductName = productName,
                        Description = description,
                        ProductTypeId = productTypeId,
                        SellerId = sellerIdOk && sellerId > 0 ? sellerId : 1,
                        MRP = mrp,
                        SellerPrice = sellerPrice,
                        ProfitPercentage = 0,
                        SellingPrice = sellerPrice,
                        DiscountPercentage = 0,
                        Quantity = quantity,
                        Status = "Pending",
                        CreatedDate = DateTime.UtcNow,
                        SourcePlatform = normalizedPlatform,
                        SourceProductId = sourceId,
                        SourceUrl = cleanUrl
                    };

                    _context.Products.Add(product);
                    await _context.SaveChangesAsync();

                    int order = 1;
                    if (imageMap.TryGetValue(productCode, out var matchedFiles))
                    {
                        foreach (var file in matchedFiles)
                        {
                            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                            var blobName = $"bulk/{productCode}/{Guid.NewGuid():N}{ext}";
                            var blobClient = container.GetBlobClient(blobName);

                            await using var fileStream = file.OpenReadStream();
                            await blobClient.UploadAsync(fileStream, overwrite: true);

                            _context.ProductImages.Add(new ProductImage
                            {
                                ProductId = product.ProductId,
                                ImageUrl = blobClient.Uri.ToString(),
                                DisplayOrder = order++,
                                CreatedDate = DateTime.UtcNow
                            });
                        }
                        await _context.SaveChangesAsync();
                    }

                    insertedProducts.Add(new
                    {
                        Row = row,
                        product.ProductId,
                        ProductCode = productCode,
                        ImagesUploaded = order - 1
                    });
                }

                await transaction.CommitAsync();

                return Ok(new
                {
                    Message = "Bulk upload completed.",
                    InsertedCount = insertedProducts.Count,
                    SkippedCount = skippedRows.Count,
                    Inserted = insertedProducts,
                    Skipped = skippedRows
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, new { Message = "Bulk upload failed.", Error = ex.Message });
            }
        }

        private static bool TryReadInt(IXLCell cell, out int value, out string rawText)
        {
            rawText = cell.GetFormattedString().Trim();

            if (cell.DataType == XLDataType.Number)
            {
                var num = cell.GetDouble();
                if (Math.Abs(num % 1) < 0.000001)
                {
                    value = Convert.ToInt32(num);
                    return true;
                }
            }

            if (int.TryParse(rawText, System.Globalization.NumberStyles.Integer | System.Globalization.NumberStyles.AllowThousands,
                System.Globalization.CultureInfo.InvariantCulture, out value))
                return true;

            var fallback = cell.GetString().Trim();
            rawText = string.IsNullOrWhiteSpace(fallback) ? rawText : fallback;
            return int.TryParse(rawText, out value);
        }

        private static bool TryReadDecimal(IXLCell cell, out decimal value)
        {
            if (cell.DataType == XLDataType.Number)
            {
                value = Convert.ToDecimal(cell.GetDouble());
                return true;
            }

            var text = cell.GetFormattedString().Trim();
            return decimal.TryParse(
                text,
                System.Globalization.NumberStyles.Number,
                System.Globalization.CultureInfo.InvariantCulture,
                out value);
        }

        [HttpPost("upload-images-by-code")]
        [RequestSizeLimit(104_857_600)]
        public async Task<IActionResult> UploadImagesByProductCode([FromForm] BulkProductImagesDto dto)
        {
            if (dto?.Images == null || !dto.Images.Any())
                return BadRequest("No images received.");

            var blobConnection = _configuration["AzureBlobStorage:ConnectionString"];
            var containerName = _configuration["AzureBlobStorage:Container"];
            if (string.IsNullOrWhiteSpace(blobConnection) || string.IsNullOrWhiteSpace(containerName))
                return BadRequest("Azure Blob Storage configuration is missing.");

            var groupedFiles = dto.Images
                .Where(f => f.Length > 0)
                .Select(f =>
                {
                    var baseName = Path.GetFileNameWithoutExtension(f.FileName).Trim().ToUpperInvariant();
                    var sku = baseName.Split('_')[0];
                    return new { Sku = sku, File = f };
                })
                .GroupBy(x => x.Sku)
                .ToDictionary(g => g.Key, g => g.Select(x => x.File).Take(5).ToList());

            var skus = groupedFiles.Keys.ToList();

            var products = await _context.Products
                .Include(p => p.ProductImages)
                .Where(p => p.SourceProductId != null && skus.Contains(p.SourceProductId.ToUpper()))
                .ToListAsync();

            var productByCode = products
                .GroupBy(p => p.SourceProductId!.ToUpperInvariant())
                .ToDictionary(g => g.Key, g => g.OrderByDescending(p => p.ProductId).First());

            var container = new BlobContainerClient(blobConnection, containerName);
            await container.CreateIfNotExistsAsync();

            int uploadedCount = 0;
            var unmatchedSkus = new List<string>();

            foreach (var (sku, files) in groupedFiles)
            {
                if (!productByCode.TryGetValue(sku, out var product))
                {
                    unmatchedSkus.Add(sku);
                    continue;
                }

                int nextOrder = product.ProductImages.Count + 1;

                foreach (var file in files)
                {
                    var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                    var blobName = $"bulk/{sku}/{Guid.NewGuid():N}{ext}";
                    var blobClient = container.GetBlobClient(blobName);

                    await using var stream = file.OpenReadStream();
                    await blobClient.UploadAsync(stream, overwrite: true);

                    _context.ProductImages.Add(new ProductImage
                    {
                        ProductId = product.ProductId,
                        ImageUrl = blobClient.Uri.ToString(),
                        DisplayOrder = nextOrder++,
                        CreatedDate = DateTime.UtcNow
                    });
                    uploadedCount++;
                }
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Images uploaded and linked.",
                UploadedCount = uploadedCount,
                MatchedProducts = products.Count,
                UnmatchedSkus = unmatchedSkus
            });
        }
        private static (string Platform, string SourceId, string CleanUrl) NormalizeMarketplaceUrl(
        string platform,
        string rawUrl,
        string fallbackCode)
    {
        var p = (platform ?? "").Trim();
        var url = (rawUrl ?? "").Trim();

        if (p.Contains("amazon", StringComparison.OrdinalIgnoreCase) || url.Contains("amazon.", StringComparison.OrdinalIgnoreCase))
        {
            var match = Regex.Match(url, @"/(?:dp|gp/product)/([A-Z0-9]{10})", RegexOptions.IgnoreCase);
            var asin = match.Success ? match.Groups[1].Value.ToUpperInvariant() : fallbackCode;
            var clean = $"https://www.amazon.in/dp/{asin}";
            return ("Amazon", asin, clean);
        }

        if (p.Contains("flipkart", StringComparison.OrdinalIgnoreCase) || url.Contains("flipkart.", StringComparison.OrdinalIgnoreCase))
        {
            var match = Regex.Match(url, @"[?&]pid=([A-Z0-9]+)", RegexOptions.IgnoreCase);
            var pid = match.Success ? match.Groups[1].Value.ToUpperInvariant() : fallbackCode;
            var clean = string.IsNullOrWhiteSpace(url) ? $"https://www.flipkart.com/p/itm?pid={pid}" : url;
            return ("Flipkart", pid, clean);
        }

        return (string.IsNullOrWhiteSpace(p) ? "Other" : p, fallbackCode, url);
    }


}
    public class BulkProductImagesDto
    {
        public List<IFormFile> Images { get; set; } = new();
    }

}
