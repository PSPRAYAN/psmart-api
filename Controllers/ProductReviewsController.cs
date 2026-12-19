
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalApp.DAL;
using PersonalApp.Model;
using System.Security.Claims;
using PersonalApp.Model.PersonalApp.DTO.ProductReviews;
using System.Linq;

namespace PersonalApp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductReviewsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public ProductReviewsController(
            AppDbContext context,
            IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        // CUSTOMER: Submit product review
        [Authorize]
        [HttpPost("add")]
        public async Task<IActionResult> AddReview(
            [FromForm] CreateProductReviewDto dto)
        {
            // 1. Get logged-in customer ID from JWT
            var userIdValue = User.FindFirst("UserId")?.Value;

            if (!int.TryParse(userIdValue, out int customerId))
                return Unauthorized("Invalid customer token.");

            // 2. Validate rating
            if (dto.Rating < 1 || dto.Rating > 5)
                return BadRequest("Rating must be between 1 and 5.");

            // 3. Verify that this order item belongs to the customer
            //    and matches the submitted product.
            var purchasedItem = await (
                from item in _context.OrderItems
                join order in _context.Orders
                    on item.OrderId equals order.OrderId
                where item.OrderItemId == dto.OrderItemId
                    && item.ProductId == dto.ProductId
                    && order.CustomerId == customerId
                select item
            ).FirstOrDefaultAsync();

            if (purchasedItem == null)
            {
                return BadRequest(
                    "You can review only products you have purchased.");
            }

            // 4. Prevent duplicate review for the same order item
            bool alreadyReviewed = await _context.ProductReviews
                .AnyAsync(x => x.OrderItemId == dto.OrderItemId);

            if (alreadyReviewed)
                return BadRequest("You have already reviewed this purchase.");

            // 5. Create review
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

            // 6. Save uploaded images
            if (dto.Images != null && dto.Images.Count > 0)
            {
                var uploadFolder = Path.Combine(
                    _environment.WebRootPath ?? "wwwroot",
                    "uploads",
                    "reviews");

                Directory.CreateDirectory(uploadFolder);

                var allowedExtensions = new[] {
                    ".jpg", ".jpeg", ".png", ".webp"
                };

                foreach (var image in dto.Images)
                {
                    if (image == null || image.Length == 0)
                        continue;

                    if (image.Length > 5 * 1024 * 1024)
                        return BadRequest("Each image must be 5 MB or smaller.");

                    var extension = Path.GetExtension(image.FileName)
                        .ToLowerInvariant();

                    if (!allowedExtensions.Contains(extension))
                        return BadRequest("Only JPG, PNG and WEBP images are allowed.");

                    var fileName = $"{Guid.NewGuid()}{extension}";
                    var filePath = Path.Combine(uploadFolder, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await image.CopyToAsync(stream);
                    }

                    var reviewImage = new ProductReviewImage
                    {
                        ReviewId = review.ReviewId,
                        ImageUrl = $"/uploads/reviews/{fileName}",
                        DisplayOrder = 0,
                        CreatedDate = DateTime.UtcNow
                    };

                    _context.ProductReviewImages.Add(reviewImage);
                }

                await _context.SaveChangesAsync();
            }

            return Ok(new
            {
                Message = "Review submitted successfully. Waiting for admin approval.",
                ReviewId = review.ReviewId,
                Status = review.Status
            });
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
