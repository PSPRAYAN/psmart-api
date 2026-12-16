namespace PersonalApp.Model
{
    public class ReturnProof
    {
        public int ReturnProofId { get; set; }

        public int ReturnRequestId { get; set; }

        public string? ImageUrl { get; set; }

        public string? Remarks { get; set; }

        public DateTime UploadedDate { get; set; }
    }
}