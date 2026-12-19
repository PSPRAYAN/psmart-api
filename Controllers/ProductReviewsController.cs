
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
    }
}
