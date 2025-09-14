namespace HotelWebApi.UserModels
{
    public class Transaction
    {
        public int? Id { get; set; }
        public int? ClientUserId { get; set; }
        public ClientUser? ClientUser { get; set; }
        public string? PaymentMethod { get; set; } // e.g., "MoMo", "Blockchain"
        public string? PaymentDetails { get; set; } // JSON string of payment details
        public decimal? TotalAmount { get; set; }
        public DateTime? TransactionDate { get; set; }
        public List<Purchase>? Purchases { get; set; }
    }
}
