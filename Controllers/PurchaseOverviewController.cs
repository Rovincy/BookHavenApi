using AutoMapper;
using HotelWebApi.Dtos.RoomType;
using HotelWebApi.UserModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelWebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PurchaseOverviewController : Controller
    {
        private readonly FrankiesHotelContext _context;
        private readonly IMapper mapper;
        public static IWebHostEnvironment _environment;
        public PurchaseOverviewController(IWebHostEnvironment environment, FrankiesHotelContext context, IMapper mapper)
        {
            _context = context;
            this.mapper = mapper;
            _environment = environment;
        }
        [HttpGet]
        public async Task<ActionResult<IEnumerable<PurchaseOverview>>> GetClaimsProviders()
        {
            var data = _context.PurchaseOverview
             .FromSqlRaw(@"
                 SELECT p.id,p.ClientUserId,cu.Name as ClientName,cu.Phone,cu.Email,p.RoomId,r.name as item,p.Quantity,p.price,p.PurchaseDate,p.TransactionId,case when p.Status is null then 'Pending Orders' else p.Status end as status,p.Quantity*p.Price as total
  FROM [BookHaven].[dbo].[Purchases] p
  JOIN Rooms r on r.id = p.RoomId
  JOIN ClientUser cu on cu.Id = p.ClientUserId
                        ")
             .ToList().OrderByDescending(x => x.PurchaseDate);
            return Ok(data);
        }
        [HttpPut]
        public async Task<ActionResult<PurchaseOverview>> PutItemOverview(PurchaseOverview dataDto)
        {
            
            var itemOverview = _context.Purchases.Where(x => x.Id == dataDto.Id).FirstOrDefault();
            itemOverview.Status = dataDto.Status;
            //var itemOverview = mapper.Map<PurchaseOverview>(data);

            //var mapTaxes = mapper.Map
            _context.Purchases.Update(itemOverview);
            await _context.SaveChangesAsync();

            return Ok(itemOverview.Id);
        }
    }
}
