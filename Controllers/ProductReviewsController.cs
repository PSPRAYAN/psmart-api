
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalApp.DAL;
using PersonalApp.Model;
using System.Security.Claims;
using PersonalApp.Model.PersonalApp.DTO.ProductReviews;
using System.Linq;
using PersonalApp.Services;


namespace PersonalApp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductReviewsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _environment;
        private readonly AzureBlobStorageService _blobStorage;

        public ProductReviewsController(
            AppDbContext context,
            IWebHostEnvironment environment, AzureBlobStorageService blobStorage)
        {
            _context = context;
            _environment = environment;
            _blobStorage = blobStorage;
        }

        // CUSTOMER: Submit product review

        [Authorize]
        [HttpPost("add")]
        public async Task<IActionResult> AddReview(
            [FromForm] CreateProductReviewDto dto)
        {
            var uploadedBlobUrls = new List<string>();

            try
            {
                // 1. Get logged-in customer ID from JWT
                var userIdValue = User.FindFirst("UserId")?.Value;

                if (!int.TryParse(userIdValue, out int customerId))
                {
                    return Unauthorized(new
                    {
                        Message = "Invalid customer login."
                    });
                }

                // 2. Validate product
                var product = await _context.Products
                    .FirstOrDefaultAsync(x =>
                        x.ProductId == dto.ProductId);

                if (product == null)
                {
                    return NotFound(new
                    {
                        Message = "Product not found."
                    });
                }

                // 3. Find purchased order item
                // Your OrderItem model has no Order navigation property.
                var orderItem = await _context.OrderItems
                    .FirstOrDefaultAsync(x =>
                        x.OrderItemId == dto.OrderItemId &&
                        x.ProductId == dto.ProductId);

                if (orderItem == null)
                {
                    return BadRequest(new
                    {
                        Message = "Invalid order item."
                    });
                }

                // 4. Check whether order belongs to logged-in customer
                var order = await _context.Orders
                    .FirstOrDefaultAsync(x =>
                        x.OrderId == orderItem.OrderId &&
                        x.CustomerId == customerId);

                if (order == null)
                {
                    return BadRequest(new
                    {
                        Message = "You cannot review this product because the order does not belong to you."
                    });
                }

                // 5. Validate rating
                if (dto.Rating < 1 || dto.Rating > 5)
                {
                    return BadRequest(new
                    {
                        Message = "Rating must be between 1 and 5."
                    });
                }

                // 6. Prevent duplicate review
                bool alreadyReviewed = await _context.ProductReviews
                    .AnyAsync(x =>
                        x.OrderItemId == dto.OrderItemId);

                if (alreadyReviewed)
                {
                    return BadRequest(new
                    {
                        Message = "You have already submitted a review for this product."
                    });
                }

                // 7. Validate images before uploading
                var images = dto.Images ?? new List<IFormFile>();

                if (images.Count > 5)
                {
                    return BadRequest(new
                    {
                        Message = "Maximum 5 images are allowed."
                    });
                }

                string[] allowedExtensions =
                {
            ".jpg", ".jpeg", ".png", ".webp"
        };

                string[] allowedContentTypes =
                {
            "image/jpeg",
            "image/png",
            "image/webp"
        };

                foreach (var file in images)
                {
                    var extension =
                        Path.GetExtension(file.FileName).ToLowerInvariant();

                    if (file.Length == 0 ||
                        file.Length > 5 * 1024 * 1024 ||
                        !allowedExtensions.Contains(extension) ||
                        !allowedContentTypes.Contains(
                            file.ContentType.ToLowerInvariant()))
                    {
                        return BadRequest(new
                        {
                            Message = "Only JPG, JPEG, PNG and WEBP images up to 5 MB are allowed."
                        });
                    }
                }

                // 8. Create review
                var review = new ProductReview
                {
                    ProductId = dto.ProductId,
                    OrderItemId = dto.OrderItemId,
                    CustomerId = customerId,
                    Rating = dto.Rating,
                    ReviewTitle = dto.ReviewTitle,
                    ReviewText = dto.ReviewText,
                    Status = "Pending",
                    CreatedDate = DateTime.UtcNow
                };

                _context.ProductReviews.Add(review);

                await _context.SaveChangesAsync();

                // 9. Upload images to Azure Blob Storage
                int displayOrder = 1;

                foreach (var file in images)
                {
                    string blobUrl =
                        await _blobStorage.UploadReviewImageAsync(file);

                    uploadedBlobUrls.Add(blobUrl);

                    var reviewImage = new ProductReviewImage
                    {
                        ReviewId = review.ReviewId,
                        ImageUrl = blobUrl,
                        DisplayOrder = displayOrder,
                        CreatedDate = DateTime.UtcNow
                    };

                    _context.ProductReviewImages.Add(reviewImage);

                    displayOrder++;
                }

                // 10. Save image URLs in SQL Server
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    Success = true,
                    Message = "Review submitted successfully. Waiting for admin approval.",
                    ReviewId = review.ReviewId,
                    Images = uploadedBlobUrls
                });
            }
            catch (Exception ex)
            {
                // Clean up blobs if upload or database save fails
                foreach (var blobUrl in uploadedBlobUrls)
                {
                    try
                    {
                        await _blobStorage.DeleteReviewImageAsync(blobUrl);
                    }
                    catch
                    {
                        // Log cleanup failure if required
                    }
                }

                return StatusCode(500, new
                {
                    Success = false,
                    Message = "Error while submitting review.",
                    Error = ex.Message,
                    InnerError = ex.InnerException?.Message
                });
            }
        }



        // PUBLIC: Get approved reviews for a product
        [HttpGet("product/{productId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetProductReviews(int productId)
        {
            // 1. Check whether the product exists
            var productExists = await _context.Products
                .AnyAsync(p => p.ProductId == productId);

            if (!productExists)
                return NotFound("Product not found.");

            // 2. Get only approved reviews
            var reviews = await _context.ProductReviews
                .Where(r => r.ProductId == productId &&
                            r.Status == "Approved")
                .Include(r => r.Images)
                .Include(r => r.SellerReply)
                .OrderByDescending(r => r.CreatedDate)
                .ToListAsync();

            // 3. Calculate rating summary
            var totalReviews = reviews.Count;

            var averageRating = totalReviews > 0
                ? Math.Round(reviews.Average(r => r.Rating), 1)
                : 0;

            var ratingBreakdown = Enumerable.Range(1, 5)
                .Reverse()
                .ToDictionary(
                    rating => rating,
                    rating => reviews.Count(r => r.Rating == rating)
                );

            // 4. Prepare review response
            var reviewList = reviews.Select(r => new
            {
                r.ReviewId,
                r.ProductId,
                r.CustomerId,
                r.Rating,
                r.ReviewTitle,
                r.ReviewText,
                r.CreatedDate,

                Images = r.Images
                    .OrderBy(i => i.DisplayOrder)
                    .Select(i => i.ImageUrl)
                    .ToList(),

                SellerReply = r.SellerReply == null
                    ? null
                    : new
                    {
                        r.SellerReply.ReplyText,
                        r.SellerReply.CreatedDate
                    }
            }).ToList();

            // 5. Return complete response
            return Ok(new
            {
                ProductId = productId,
                TotalReviews = totalReviews,
                AverageRating = averageRating,
                RatingBreakdown = ratingBreakdown,
                Reviews = reviewList
            });
        }

        // ADMIN: Approve or reject a product review
        [Authorize(Roles = "Admin")]
        [HttpPut("admin/update-status/{reviewId}")]
        public async Task<IActionResult> UpdateReviewStatus(
            int reviewId,
            [FromBody] UpdateReviewStatusDto dto)
        {
            if (dto == null ||
                (dto.Status != "Approved" && dto.Status != "Rejected"))
            {
                return BadRequest(
                    "Status must be Approved or Rejected.");
            }

            var review = await _context.ProductReviews
                .FirstOrDefaultAsync(r => r.ReviewId == reviewId);

            if (review == null)
                return NotFound("Review not found.");

            review.Status = dto.Status;
            review.UpdatedDate = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = $"Review {dto.Status.ToLower()} successfully.",
                ReviewId = review.ReviewId,
                Status = review.Status
            });
        }

        // CUSTOMER: Get my submitted reviews
        [Authorize]
        [HttpGet("my-reviews")]
        public async Task<IActionResult> GetMyReviews()
        {
            // 1. Get logged-in customer ID from JWT
            var userIdValue = User.FindFirst("UserId")?.Value;

            if (!int.TryParse(userIdValue, out int customerId))
                return Unauthorized("Invalid customer token.");

            // 2. Get reviews submitted by this customer
            var reviews = await _context.ProductReviews
                .Where(r => r.CustomerId == customerId)
                .Include(r => r.Product)
                .Include(r => r.Images)
                .Include(r => r.SellerReply)
                .OrderByDescending(r => r.CreatedDate)
                .Select(r => new
                {
                    r.ReviewId,
                    r.ProductId,
                    ProductName = r.Product.ProductName,
                    r.OrderItemId,
                    r.Rating,
                    r.ReviewTitle,
                    r.ReviewText,
                    r.Status,
                    r.CreatedDate,
                    r.UpdatedDate,

                    Images = r.Images
                        .OrderBy(i => i.DisplayOrder)
                        .Select(i => i.ImageUrl)
                        .ToList(),

                    SellerReply = r.SellerReply == null
                        ? null
                        : new
                        {
                            r.SellerReply.ReplyText,
                            r.SellerReply.CreatedDate
                        }
                })
                .ToListAsync();

            // 3. Return customer reviews
            return Ok(new
            {
                TotalReviews = reviews.Count,
                PendingCount = reviews.Count(r => r.Status == "Pending"),
                ApprovedCount = reviews.Count(r => r.Status == "Approved"),
                RejectedCount = reviews.Count(r => r.Status == "Rejected"),
                Reviews = reviews
            });
        }


        // ADMIN: Get all pending product reviews
        [Authorize(Roles = "Admin")]
        [HttpGet("admin/pending-reviews")]
        public async Task<IActionResult> GetPendingReviews()
        {
            // 1. Get all pending reviews
            var reviews = await _context.ProductReviews
                .Where(r => r.Status == "Pending")
                .Include(r => r.Product)
                .Include(r => r.Images)
                .OrderByDescending(r => r.CreatedDate)
                .Select(r => new
                {
                    r.ReviewId,
                    r.ProductId,
                    ProductName = r.Product.ProductName,

                    r.OrderItemId,
                    r.CustomerId,
                    r.Rating,
                    r.ReviewTitle,
                    r.ReviewText,
                    r.Status,
                    r.CreatedDate,

                    Images = r.Images
                        .OrderBy(i => i.DisplayOrder)
                        .Select(i => i.ImageUrl)
                        .ToList()
                })
                .ToListAsync();

            // 2. Return pending reviews
            return Ok(new
            {
                TotalPendingReviews = reviews.Count,
                Reviews = reviews
            });
        }


        // SELLER: Reply to a customer review
        [Authorize(Roles = "Seller")]
        [HttpPost("seller/reply/{reviewId}")]
        public async Task<IActionResult> ReplyToReview(
            int reviewId,
            [FromBody] SellerReviewReplyDto dto)
        {
            // 1. Get seller ID from JWT
            var userIdValue = User.FindFirst("UserId")?.Value;

            if (!int.TryParse(userIdValue, out int sellerId))
                return Unauthorized("Invalid seller token.");

            // 2. Validate reply
            if (dto == null || string.IsNullOrWhiteSpace(dto.ReplyText))
                return BadRequest("Reply text is required.");

            var replyText = dto.ReplyText.Trim();

            if (replyText.Length > 2000)
                return BadRequest("Reply cannot exceed 2000 characters.");

            // 3. Find review and product
            var review = await _context.ProductReviews
                .Include(r => r.Product)
                .Include(r => r.SellerReply)
                .FirstOrDefaultAsync(r => r.ReviewId == reviewId);

            if (review == null)
                return NotFound("Review not found.");

            // 4. Verify product ownership
            if (review.Product.SellerId != sellerId)
                return Forbid("You cannot reply to another seller's review.");

            // 5. Allow replies only to approved reviews
            if (review.Status != "Approved")
                return BadRequest(
                    "You can reply only to approved reviews.");

            // 6. Create or update seller reply
            if (review.SellerReply == null)
            {
                var reply = new SellerReviewReply
                {
                    ReviewId = reviewId,
                    SellerId = sellerId,
                    ReplyText = replyText,
                    CreatedDate = DateTime.UtcNow
                };

                _context.SellerReviewReplies.Add(reply);
            }
            else
            {
                // Only the owning seller can update the existing reply
                if (review.SellerReply.SellerId != sellerId)
                    return Forbid();

                review.SellerReply.ReplyText = replyText;
                review.SellerReply.UpdatedDate = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Seller reply saved successfully.",
                ReviewId = reviewId,
                SellerId = sellerId,
                ReplyText = replyText
            });
        }

    }
}
