using Microsoft.AspNetCore.Http;

namespace PersonalApp.Model
{
    public class BulkProductUploadDto
    {
        public IFormFile ExcelFile { get; set; } = default!;
        public List<IFormFile> Images { get; set; } = new();
    }
}
