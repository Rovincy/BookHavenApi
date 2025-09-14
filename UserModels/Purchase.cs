namespace HotelWebApi.UserModels
{
    public class Purchase
    {
        public int? Id { get; set; }
        public int? ClientUserId { get; set; }
        public ClientUser? ClientUser { get; set; }
        public int? RoomId { get; set; }
        public Room? Room { get; set; }
        public int? Quantity { get; set; }
        public decimal? Price { get; set; }
        public DateTime? PurchaseDate { get; set; }
        public int? TransactionId { get; set; }
        public Transaction? Transaction { get; set; }
        public string? Status { get; set; }
    }
}
