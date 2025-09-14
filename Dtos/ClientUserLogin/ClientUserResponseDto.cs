namespace HotelWebApi.Dtos.ClientUserLogin
{
    public class ClientUserResponseDto
    {
        public int Id { get; set; } // Added Id
        public string? Name { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Token { get; set; }
    }
}
