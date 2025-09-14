namespace HotelWebApi.Dtos.ClientUserLogin
{
    public class PurchaseHistoryDto
    {
        public int PurchaseId { get; set; }
        public DateTime PurchaseDate { get; set; }
        public int BookId { get; set; }
        public string BookName { get; set; }
        public string RoomTypeName { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }
        public string Image { get; set; }
    }
}
