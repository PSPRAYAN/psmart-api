
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalApp.DAL;
using PersonalApp.Model;

namespace PersonalApp.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ReturnOrdersController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ReturnOrdersController(AppDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // CUSTOMER - CREATE RETURN REQUEST
        // ==========================================

        [HttpPost("request")]
        public async Task<IActionResult> CreateReturn(
            [FromBody] ReturnOrderRequestDto dto)
        {
            if (dto == null ||
                dto.CustomerId <= 0 ||
                dto.OrderId <= 0 ||
                string.IsNullOrWhiteSpace(dto.ReturnReason))
            {
                return BadRequest("Invalid return request.");
            }

            string returnType = dto.ReturnType.Trim();

            if (returnType != "Order" && returnType != "Items")
                return BadRequest("Invalid return type.");

            var order = await _context.Orders
                .FirstOrDefaultAsync(x =>
                    x.OrderId == dto.OrderId &&
                    x.CustomerId == dto.CustomerId);

            if (order == null)
                return NotFound("Order not found.");

            if (order.DeliveredDate == null)
                return BadRequest(
                    "Return is available only after delivery.");

            if (order.DeliveredDate.Value > DateTime.UtcNow)
                return BadRequest("Invalid delivery date.");

            if (DateTime.UtcNow >
                order.DeliveredDate.Value.AddDays(7))
            {
                return BadRequest(
                    "Return window of 7 days has expired.");
            }

            var orderItems = await _context.OrderItems
                .Where(x => x.OrderId == dto.OrderId)
                .ToListAsync();

            if (!orderItems.Any())
                return BadRequest("No order items found.");

            // Get previously requested quantities.
            var previousReturns = await (
                from r in _context.ReturnOrders
                join ri in _context.ReturnOrderItems
                    on r.ReturnOrderId equals ri.ReturnOrderId
                where r.OrderId == dto.OrderId &&
                      r.ReturnStatus != "Rejected" &&
                      r.ReturnStatus != "Cancelled"
                group ri by ri.OrderItemId into g
                select new
                {
                    OrderItemId = g.Key,
                    Quantity = g.Sum(x => x.ReturnQuantity)
                }
            ).ToListAsync();

            var returnedMap = previousReturns
                .ToDictionary(x => x.OrderItemId, x => x.Quantity);

            var selectedItems = new List<(OrderItem Item, int Quantity)>();

            if (returnType == "Order")
            {
                foreach (var item in orderItems)
                {
                    int alreadyReturned =
                        returnedMap.GetValueOrDefault(
                            item.OrderItemId, 0);

                    int remaining =
                        item.Quantity - alreadyReturned;

                    if (remaining > 0)
                        selectedItems.Add((item, remaining));
                }
            }
            else
            {
                if (dto.Items == null || !dto.Items.Any())
                    return BadRequest(
                        "Select at least one product.");

                if (dto.Items.Any(x => x.ReturnQuantity <= 0))
                    return BadRequest(
                        "Invalid return quantity.");

                if (dto.Items.Select(x => x.OrderItemId)
                    .Distinct().Count() != dto.Items.Count)
                    return BadRequest(
                        "Duplicate order items are not allowed.");

                foreach (var requested in dto.Items)
                {
                    var item = orderItems.FirstOrDefault(
                        x => x.OrderItemId ==
                             requested.OrderItemId);

                    if (item == null)
                        return BadRequest(
                            "Invalid order item.");

                    int alreadyReturned =
                        returnedMap.GetValueOrDefault(
                            item.OrderItemId, 0);

                    int remaining =
                        item.Quantity - alreadyReturned;

                    if (requested.ReturnQuantity > remaining)
                        return BadRequest(
                            "Return quantity exceeds available quantity.");

                    selectedItems.Add(
                        (item, requested.ReturnQuantity));
                }
            }

            if (!selectedItems.Any())
                return BadRequest(
                    "No eligible products available for return.");

            decimal refundAmount = selectedItems.Sum(x =>
                x.Item.SellingPrice * x.Quantity);

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                var returnOrder = new ReturnOrder
                {
                    CustomerId = dto.CustomerId,
                    OrderId = dto.OrderId,
                    ReturnType = returnType,
                    ReturnReason = dto.ReturnReason.Trim(),
                    AdditionalComments =
                        dto.AdditionalComments,
                    ReturnStatus = "Requested",
                    RefundStatus = "Pending",
                    RefundAmount = refundAmount,
                    RequestedDate = DateTime.UtcNow
                };

                _context.ReturnOrders.Add(returnOrder);

                await _context.SaveChangesAsync();

                foreach (var selected in selectedItems)
                {
                    _context.ReturnOrderItems.Add(
                        new ReturnOrderItem
                        {
                            ReturnOrderId =
                                returnOrder.ReturnOrderId,

                            OrderItemId =
                                selected.Item.OrderItemId,

                            ProductId =
                                selected.Item.ProductId,

                            ReturnQuantity =
                                selected.Quantity,

                            UnitPrice =
                                selected.Item.SellingPrice,

                            ReturnAmount =
                                selected.Item.SellingPrice *
                                selected.Quantity
                        });
                }

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                return Ok(new
                {
                    Success = true,
                    returnOrder.ReturnOrderId,
                    returnOrder.OrderId,
                    returnOrder.ReturnType,
                    returnOrder.ReturnStatus,
                    returnOrder.RefundAmount,
                    Message = "Return request submitted successfully."
                });
            }
            catch
            {
                await transaction.RollbackAsync();

                return StatusCode(500,
                    "Unable to create return request.");
            }
        }

        // ==========================================
        // CUSTOMER - GET RETURN HISTORY
        // ==========================================

        [HttpGet("customer/{customerId}")]
        public async Task<IActionResult> GetCustomerReturns(
            int customerId)
        {
            var returns = await _context.ReturnOrders
                .AsNoTracking()
                .Where(x => x.CustomerId == customerId)
                .Include(x => x.Items)
                .OrderByDescending(x => x.RequestedDate)
                .ToListAsync();

            return Ok(returns);
        }

        // ==========================================
        // ADMIN - GET ALL RETURN REQUESTS
        // ==========================================

        [HttpGet("admin/all")]
        public async Task<IActionResult> GetAllReturns()
        {
            var returns = await _context.ReturnOrders
                .AsNoTracking()
                .Include(x => x.Items)
                .OrderByDescending(x => x.RequestedDate)
                .ToListAsync();

            return Ok(returns);
        }

        // ==========================================
        // ADMIN - APPROVE RETURN
        // ==========================================

        [HttpPut("approve/{returnOrderId}")]
        public async Task<IActionResult> ApproveReturn(
            int returnOrderId,
            [FromBody] AdminReturnUpdateDto dto)
        {
            var request = await _context.ReturnOrders
                .FirstOrDefaultAsync(x =>
                    x.ReturnOrderId == returnOrderId);

            if (request == null)
                return NotFound("Return request not found.");

            if (request.ReturnStatus != "Requested")
                return BadRequest(
                    "Only requested returns can be approved.");

            request.ReturnStatus = "Approved";
            request.RefundStatus = "Approved";
            request.ApprovedDate = DateTime.UtcNow;
            request.AdminRemarks = dto?.AdminRemarks;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Return approved successfully."
            });
        }

        // ==========================================
        // ADMIN - REJECT RETURN
        // ==========================================

        [HttpPut("reject/{returnOrderId}")]
        public async Task<IActionResult> RejectReturn(
            int returnOrderId,
            [FromBody] AdminReturnUpdateDto dto)
        {
            var request = await _context.ReturnOrders
                .FirstOrDefaultAsync(x =>
                    x.ReturnOrderId == returnOrderId);

            if (request == null)
                return NotFound();

            if (request.ReturnStatus != "Requested")
                return BadRequest(
                    "Only requested returns can be rejected.");

            request.ReturnStatus = "Rejected";
            request.RefundStatus = "Rejected";
            request.RejectedDate = DateTime.UtcNow;
            request.AdminRemarks = dto?.AdminRemarks;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Return rejected."
            });
        }

        // ==========================================
        // ADMIN - UPDATE RETURN / REFUND STATUS
        // ==========================================

        [HttpPut("update-status/{returnOrderId}")]
        public async Task<IActionResult> UpdateStatus(
            int returnOrderId,
            [FromBody] AdminRefundUpdateDto dto)
        {
            var request = await _context.ReturnOrders
                .FirstOrDefaultAsync(x =>
                    x.ReturnOrderId == returnOrderId);

            if (request == null)
                return NotFound();

            var allowedStatuses = new[]
            {
                "Pickup Scheduled",
                "Product Received",
                "Refund Processing",
                "Refund Completed"
            };

            if (!allowedStatuses.Contains(dto.RefundStatus) &&
                dto.RefundStatus != "Pickup Scheduled" &&
                dto.RefundStatus != "Product Received")
            {
                return BadRequest("Invalid status.");
            }

            if (request.ReturnStatus == "Rejected" ||
                request.ReturnStatus == "Cancelled")
            {
                return BadRequest(
                    "This return cannot be updated.");
            }

            if (request.ReturnStatus == "Requested")
                return BadRequest(
                    "Approve the return before updating its status.");

            if (dto.RefundStatus == "Refund Completed" ||
                dto.RefundStatus == "Completed")
            {
                if (request.ReturnStatus != "Product Received" &&
                    request.ReturnStatus != "Refund Processing")
                    return BadRequest(
                        "Product must be received before refund completion.");

                request.ReturnStatus = "Refund Completed";
                request.RefundStatus = "Completed";
                request.RefundCompletedDate = DateTime.UtcNow;
            }
            else if (dto.RefundStatus == "Pickup Scheduled")
            {
                request.ReturnStatus = "Pickup Scheduled";
            }
            else if (dto.RefundStatus == "Product Received")
            {
                request.ReturnStatus = "Product Received";
            }
            else if (dto.RefundStatus == "Refund Processing")
            {
                request.ReturnStatus = "Refund Processing";
                request.RefundStatus = "Processing";
            }

            request.AdminRemarks = dto.AdminRemarks;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Return status updated successfully.",
                request.ReturnStatus,
                request.RefundStatus
            });
        }
    }
}
