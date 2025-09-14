namespace HotelWebApi.Dtos.Purchase
{
    public class PurchaseRequestDto
    {
        public int? ClientUserId { get; set; } // Added for frontend clarity
        public string? PaymentMethod { get; set; }
        public object? PaymentDetails { get; set; }
        public List<PurchaseDto>? Items { get; set; }
    }
}
