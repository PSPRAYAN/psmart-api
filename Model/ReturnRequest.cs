namespace PersonalApp.Model
{
    public class ReturnRequest
    {
        public int ReturnRequestId { get; set; }

        public int OrderId { get; set; }

        public string? Reason { get; set; }

        public string? Status { get; set; }

        public DateTime RequestDate { get; set; }
    }
}