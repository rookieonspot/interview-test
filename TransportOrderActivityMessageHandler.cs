using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SpotGo.Services.DataAccess;
using SpotGo.Services.DataAccess.Entities.TransportOrders;
using SpotGo.Services.Messaging.Abstraction;
using SpotGo.Services.Messaging.Messages;
using SpotGo.Services.Models;
using SpotGo.Services.Models.TransportOrders;

namespace SpotGo.Services.Handlers
{
    public class TransportOrderActivityMessageHandler : IMessageHandler<TransportOrderActivityMessage>
    {
        private static class ActivitySkipReasons
        {
            public const string OrderNotFound = "order_not_found";
            public const string LocationNotOnOrder = "location_not_on_order";
            public const string TerminalStatus = "terminal_status";
            public const string AlreadyStatus = "already_status";
        }

        private readonly SpotGoDbContext _dbContext;
        private readonly ILogger<TransportOrderActivityMessageHandler> _logger;

        public TransportOrderActivityMessageHandler(SpotGoDbContext dbContext,
            ILogger<TransportOrderActivityMessageHandler> logger)
        {
            _dbContext = dbContext;
            _logger = logger;
        }

        public async Task<MessageHandlerResult> HandleAsync(TransportOrderActivityMessage message,
            CancellationToken cancellationToken = default)
        {
            if (message is null || !message.OrderId.HasValue || !message.LocationId.HasValue)
            {
                return MessageHandlerResult.Succeeded;
            }

            if (!EnumerationType.TryParse<TransportOrderActivityKind, int>(message.Kind, out var kind))
            {
                _logger.LogWarning("Unknown activity kind {Kind}; skipping", message.Kind);
                return MessageHandlerResult.Succeeded;
            }

            var order = await _dbContext.TransportOrders
                .Include(x => x.Locations)
                .FirstOrDefaultAsync(
                    x => x.OrderId == message.OrderId.Value && x.CompanyId == message.CompanyId,
                    cancellationToken);
            if (order is null)
            {
                _logger.LogInformation("Skipping activity: {Reason}", ActivitySkipReasons.OrderNotFound);
                return MessageHandlerResult.Succeeded;
            }

            if (order.Locations.All(x => x.LocationId != message.LocationId.Value))
            {
                _logger.LogInformation("Skipping activity: {Reason}", ActivitySkipReasons.LocationNotOnOrder);
                return MessageHandlerResult.Succeeded;
            }

            if (IsTerminal(order.Status))
            {
                _logger.LogInformation("Skipping activity: {Reason}", ActivitySkipReasons.TerminalStatus);
                return MessageHandlerResult.Succeeded;
            }

            var next = ResolveStatus(order, kind, message.LocationId.Value);
            if (next is null || order.Status == next.Id)
            {
                _logger.LogInformation("Skipping activity: {Reason}", ActivitySkipReasons.AlreadyStatus);
                return MessageHandlerResult.Succeeded;
            }

            order.SetStatus(next);
            order.Touch();
            await _dbContext.SaveChangesAsync(cancellationToken);

            return MessageHandlerResult.Succeeded;
        }

        private static TransportOrderStatus ResolveStatus(TransportOrderEntity order,
            TransportOrderActivityKind kind, int locationId)
        {
            if (kind.Id == TransportOrderActivityKind.ActionEnded.Id
                && order.UnloadingLocation?.LocationId == locationId)
            {
                return TransportOrderStatus.Delivered;
            }

            if (kind.Id == TransportOrderActivityKind.Arrive.Id
                || kind.Id == TransportOrderActivityKind.ActionEnded.Id
                || kind.Id == TransportOrderActivityKind.Visited.Id)
            {
                return TransportOrderStatus.InProgress;
            }

            return null;
        }

        private static bool IsTerminal(int status)
        {
            return status == TransportOrderStatus.Delivered.Id
                || status == TransportOrderStatus.Finished.Id
                || status == TransportOrderStatus.Cancelled.Id;
        }
    }
}
