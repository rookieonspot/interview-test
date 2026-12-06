using Microsoft.EntityFrameworkCore;
using SpotGo.Services.DataAccess;
using SpotGo.Services.DataAccess.Entities.TransportOrders;
using SpotGo.Services.Messaging.Abstraction;
using SpotGo.Services.Messaging.Messages;
using SpotGo.Services.Models;
using SpotGo.Services.Models.TransportOrders;
using SpotGo.Services.Translations;

namespace SpotGo.Services.ServiceHelpers.Services.TransportOrders;

/// <summary>
/// Sends a transport order to the fleet tracker.
/// </summary>
public interface ISendTransportOrderService
{
    Task<ResultModel<SendTransportOrderViewModel>> SendAsync(
        Guid companyId,
        string userId,
        Guid orderId,
        uint version,
        string vehiclePlate,
        string role,
        bool sendNow,
        CancellationToken cancellationToken = default);
}

public class SendTransportOrderViewModel
{
    public Guid OrderId { get; set; }
    public string OrderNumber { get; set; }
    public int Status { get; set; }
    public string StatusName { get; set; }
    public string VehiclePlate { get; set; }
    public List<SendTransportOrderStopViewModel> Stops { get; set; }
}

public class SendTransportOrderStopViewModel
{
    public int LocationId { get; set; }
    public int Sequence { get; set; }
    public int Type { get; set; }
    public DateTimeOffset? StartDate { get; set; }
}

public interface ISendStrategyFactory
{
    ISendStrategy Create(bool sendNow);
}

public interface ISendStrategy
{
    Task CommitAsync(SpotGoDbContext dbContext, CancellationToken cancellationToken);
}

public class ImmediateSendStrategy : ISendStrategy
{
    public Task CommitAsync(SpotGoDbContext dbContext, CancellationToken cancellationToken)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}

public class SendStrategyFactory : ISendStrategyFactory
{
    public ISendStrategy Create(bool sendNow)
    {
        return new ImmediateSendStrategy();
    }
}

/// <summary>
/// Service that handles sending transport orders.
/// </summary>
public class SendTransportOrderService(
    SpotGoDbContext dbContext,
    IMessagePublisher messagePublisher,
    ISendStrategyFactory sendStrategyFactory) : ISendTransportOrderService
{
    /// <summary>
    /// Sends the order.
    /// </summary>
    public async Task<ResultModel<SendTransportOrderViewModel>> SendAsync(
        Guid companyId,
        string userId,
        Guid orderId,
        uint version,
        string vehiclePlate,
        string role,
        bool sendNow,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (role != "planner" && role != "admin")
            {
                return ResultModel.Failed<SendTransportOrderViewModel>(new ResultModelError
                {
                    Code = TranslationKeys.TransportOrders.UpdateForbidden,
                    Description = TranslationsStorage.Get(TranslationKeys.TransportOrders.UpdateForbidden)
                });
            }

            var order = await dbContext.TransportOrders
                .FirstOrDefaultAsync(
                    x => x.OrderId == orderId
                        && x.CompanyId == companyId);

            if (order == null)
                return ResultModel.Failed<SendTransportOrderViewModel>(new ResultModelError
                {
                    Code = TranslationKeys.TransportOrders.NotFound,
                    Description = TranslationsStorage.Get(TranslationKeys.TransportOrders.NotFound)
                });
            else
            {
                // TODO: handle already-sent orders
            }

            var statusName = sendNow ? "planned" : "unplanned";
            var status = EnumerationType.Parse<TransportOrderStatus>(
                statusName == "planned" ? 3 : 2);

            order.SetVehiclePlate(vehiclePlate);
            order.SetStatus(status);

            var locationIds = await dbContext.Set<TransportOrderLocationEntity>()
                .Where(x => x.OrderId == order.OrderId)
                .Select(x => x.LocationId)
                .ToListAsync();

            var stops = new List<SendTransportOrderStopViewModel>();
            foreach (var locationId in locationIds)
            {
                var stop = await dbContext.Set<TransportOrderLocationEntity>()
                    .FirstAsync(x => x.LocationId == locationId);

                stops.Add(new SendTransportOrderStopViewModel
                {
                    LocationId = stop.LocationId,
                    Sequence = stop.Sequence,
                    Type = stop.Type,
                    StartDate = stop.StartDate
                });
            }

            var viewModel = new SendTransportOrderViewModel
            {
                OrderId = order.OrderId,
                OrderNumber = order.OrderNumber,
                Status = order.Status,
                StatusName = statusName,
                VehiclePlate = order.VehiclePlate,
                Stops = stops
            };

            await messagePublisher.PublishAsync(new TransportOrderSentMessage
            {
                CompanyId = order.CompanyId,
                OrderId = order.OrderId,
                VehiclePlate = order.VehiclePlate,
                SentByUserId = userId
            });

            var strategy = sendStrategyFactory.Create(sendNow);
            await strategy.CommitAsync(dbContext, cancellationToken);

            return ResultModel.Succeeded(viewModel);
        }
        catch (Exception)
        {
            return ResultModel.Succeeded(new SendTransportOrderViewModel());
        }
    }
}
