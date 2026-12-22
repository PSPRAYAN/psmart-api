using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalApp.DAL;
using PersonalApp.Model;

namespace PersonalApp.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CustomerAddressController : ControllerBase
    {
        private readonly AppDbContext _context;

        public CustomerAddressController(
            AppDbContext context)
        {
            _context = context;
        }


        [HttpPost]
        public async Task<IActionResult> AddAddress(
            CustomerAddress address)
        {
            var existingAddresses = await _context.CustomerAddress
                .Where(x => x.CustomerId == address.CustomerId)
                .ToListAsync();

            if (existingAddresses.Count == 0)
            {
                address.IsDefault = true;
            }

            if (address.IsDefault)
            {
                foreach (var existing in existingAddresses)
                {
                    existing.IsDefault = false;
                }
            }

            address.CreatedDate = DateTime.UtcNow;

            await _context.CustomerAddress.AddAsync(address);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Address Added Successfully",
                AddressId = address.AddressId
            });
        }

        [HttpGet("pincode/{pin}")]
        public async Task<IActionResult> GetPincode(
    string pin)
        {
            using HttpClient client = new();

            var response =
                await client.GetStringAsync(
                    $"https://api.postalpincode.in/pincode/{pin}"
                );

            return Content(
                response,
                "application/json");
        }

        [HttpGet("{customerId}")]
        public async Task<IActionResult> GetAddresses(
            int customerId)
        {
            var addresses =
                await _context.CustomerAddress
                .Where(x => x.CustomerId == customerId)
                .OrderByDescending(x => x.IsDefault)
                .ThenByDescending(x => x.AddressId)
                .ToListAsync();

            return Ok(addresses);
        }
        [HttpGet("by-id/{addressId}")]
        public async Task<IActionResult> GetAddressById(
    int addressId)
        {
            var address =
                await _context.CustomerAddress
                .FirstOrDefaultAsync(
                    x => x.AddressId == addressId);

            if (address == null)
                return NotFound();

            return Ok(address);
        }

        [HttpPut]
        public async Task<IActionResult> UpdateAddress(
            CustomerAddress address)
        {
            var existing =
                await _context.CustomerAddress
                .FirstOrDefaultAsync(
                    x => x.AddressId ==
                    address.AddressId);

            if (existing == null)
                return NotFound();

            existing.FullName =
                address.FullName;

            existing.MobileNumber =
                address.MobileNumber;

            existing.HouseNo =
                address.HouseNo;

            existing.Area =
                address.Area;

            existing.City =
                address.City;

            existing.State =
                address.State;

            existing.Pincode =
                address.Pincode;

            existing.Landmark =
                address.Landmark;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Address Updated"
            });
        }

        [HttpDelete("{addressId}")]
        public async Task<IActionResult> DeleteAddress(
            int addressId)
        {
            var address =
                await _context.CustomerAddress
                .FirstOrDefaultAsync(
                    x => x.AddressId == addressId);

            if (address == null)
                return NotFound();

            _context.CustomerAddress
                .Remove(address);

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Address Deleted"
            });
        }
        [HttpGet("default/{customerId}")]
        public async Task<IActionResult> GetDefaultAddress(
    int customerId)
        {
            var address =
                await _context.CustomerAddress
                .FirstOrDefaultAsync(x =>
                    x.CustomerId == customerId &&
                    x.IsDefault);

            if (address == null)
            {
                return NotFound(
                    "Default Address Not Found");
            }

            return Ok(address);
        }

        [HttpPut("set-default/{customerId}/{addressId}")]
        public async Task<IActionResult> SetDefaultAddress(
            int customerId,
            int addressId)
        {
            var addresses = await _context.CustomerAddress
                .Where(x => x.CustomerId == customerId)
                .ToListAsync();

            var selectedAddress = addresses
                .FirstOrDefault(x => x.AddressId == addressId);

            if (selectedAddress == null)
                return NotFound("Address not found.");

            foreach (var address in addresses)
            {
                address.IsDefault =
                    address.AddressId == addressId;
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Default address updated successfully"
            });
        }

    }
}