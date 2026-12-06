using Microsoft.EntityFrameworkCore;
using SpotGo.Services.DataAccess;
using SpotGo.Services.DataAccess.Entities.TransportOrders;
using SpotGo.Services.Models;
using SpotGo.Services.Translations;

namespace SpotGo.Services.ServiceHelpers.Services.TransportOrders
{
    public interface ISendTransportOrderService
    {
        Task<ResultModel<TransportOrderEntity>> SendAsync(Guid companyId, string userId,
            Guid orderId, uint version, string vehiclePlate,
            CancellationToken cancellationToken = default);
    }

    public class SendTransportOrderService : ISendTransportOrderService
    {
        private readonly SpotGoDbContext _dbContext;

        public SendTransportOrderService(SpotGoDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<ResultModel<TransportOrderEntity>> SendAsync(Guid companyId, string userId,
            Guid orderId, uint version, string vehiclePlate,
            CancellationToken cancellationToken = default)
        {
            var order = await _dbContext.TransportOrders
                .Include(x => x.Locations)
                .FirstOrDefaultAsync(x => x.OrderId == orderId && x.CompanyId == companyId,
                    cancellationToken);
            if (order is null)
            {
                return ResultModel.Failed<TransportOrderEntity>(new ResultModelError
                {
                    Code = TranslationKeys.TransportOrders.NotFound,
                    DescriptionTranslationKey = TranslationKeys.TransportOrders.NotFound
                });
            }

            return ResultModel.Succeeded(order);
        }
    }
}
