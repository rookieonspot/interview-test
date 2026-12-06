namespace SpotGo.Services.Models.TransportOrders
{
    public class TransportOrderStatus : EnumerationType<int>
    {
        public static readonly TransportOrderStatus ReadyForForwarding = new(1, "transportOrderStatus.readyForForwarding");
        public static readonly TransportOrderStatus Unplanned = new(2, "transportOrderStatus.unplanned");
        public static readonly TransportOrderStatus Planned = new(3, "transportOrderStatus.planned");
        public static readonly TransportOrderStatus InProgress = new(4, "transportOrderStatus.inProgress");
        public static readonly TransportOrderStatus Delivered = new(5, "transportOrderStatus.delivered");
        public static readonly TransportOrderStatus Finished = new(6, "transportOrderStatus.finished");
        public static readonly TransportOrderStatus Cancelled = new(7, "transportOrderStatus.cancelled");

        public static readonly int[] CapacityHoldingIds =
        [
            ReadyForForwarding.Id,
            Unplanned.Id,
            Planned.Id,
            InProgress.Id
        ];

        public TransportOrderStatus(int id, string translationKey) : base(id, translationKey)
        {
        }

        public static bool IsCapacityHolding(int status) => CapacityHoldingIds.Contains(status);

        public static bool IsIntegrationUpdatable(int status)
        {
            return status != Cancelled.Id
                && status != Delivered.Id
                && status != Finished.Id;
        }
    }
}
