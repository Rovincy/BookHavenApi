namespace HotelWebApi.UserModels
{
    public class PurchaseOverview
    {
        public int? Id { get; set; }
        public int? ClientUserId { get; set; }
        public string? ClientName { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        //public ClientUser? ClientUser { get; set; }
        public int? RoomId { get; set; }
        public string? Item { get; set; }
        public Room? Room { get; set; }
        public int? Quantity { get; set; }
        public decimal? Price { get; set; }
        public decimal? Total { get; set; }
        public DateTime? PurchaseDate { get; set; }
        public int? TransactionId { get; set; }
        public string? Status { get; set; }
        public Transaction? Transaction { get; set; }
    }
}
