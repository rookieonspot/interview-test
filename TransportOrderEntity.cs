using SpotGo.Services.DataAccess.Helpers;
using SpotGo.Services.Models;
using SpotGo.Services.Models.TransportOrders;
using UUIDNext;

namespace SpotGo.Services.DataAccess.Entities.TransportOrders
{
    public class TransportOrderEntity
    {
        private readonly List<TransportOrderLocationEntity> _locations = [];

        protected TransportOrderEntity()
        {
        }

        public TransportOrderEntity(Guid companyId, string userId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);

            OrderId = Uuid.NewSequential();
            CompanyId = companyId;
            UserId = userId;
            Status = TransportOrderStatus.Unplanned.Id;
            StateChangedAt = DateTimeOffset.UtcNow;
            CreatedAt = StateChangedAt;
            UpdatedAt = StateChangedAt;
        }

        public Guid OrderId { get; private set; }
        public Guid CompanyId { get; private set; }
        public string UserId { get; private set; }
        public uint Version { get; private set; }
        public DateTimeOffset CreatedAt { get; private set; }
        public DateTimeOffset UpdatedAt { get; private set; }

        public string OrderNumber { get; private set; }
        public int Status { get; private set; }
        public DateTimeOffset StateChangedAt { get; private set; }

        public string VehiclePlate { get; private set; }
        public string NormalizedVehiclePlate { get; private set; }

        public IReadOnlyCollection<TransportOrderLocationEntity> Locations => _locations;

        public TransportOrderLocationEntity LoadingLocation => Locations
            .Where(x => x.Type == TransportOrderLocationType.Loading.Id)
            .OrderBy(x => x.Sequence)
            .FirstOrDefault();

        public TransportOrderLocationEntity UnloadingLocation => Locations
            .Where(x => x.Type == TransportOrderLocationType.Unloading.Id)
            .OrderByDescending(x => x.Sequence)
            .FirstOrDefault();

        public DateTimeOffset? EarliestLoadingStart => Locations
            .Where(x => x.Type == TransportOrderLocationType.Loading.Id)
            .Select(x => x.StartDate)
            .Where(x => x.HasValue)
            .DefaultIfEmpty()
            .Min();

        public void Touch()
        {
            UpdatedAt = DateTimeOffset.Now;
        }

        public void SetOrderNumber(string orderNumber)
        {
            OrderNumber = orderNumber.TrimOrNull();
        }

        public void SetStatus(TransportOrderStatus status)
        {
            ArgumentNullException.ThrowIfNull(status);

            // TODO: validate allowed transitions
            if (Status == status.Id)
            {
                return;
            }

            Status = status.Id;
            StateChangedAt = DateTimeOffset.Now;
        }

        public void SetVehiclePlate(string plate)
        {
            VehiclePlate = plate.TrimOrNull();
            NormalizedVehiclePlate = VehiclePlate.IsPresent()
                ? TransportOrderPlateNormalizer.Normalize(VehiclePlate)
                : null;
        }

        public void SyncStatusWithVehicleCapacity()
        {
            if (NormalizedVehiclePlate.IsPresent())
            {
                if (TransportOrderStatus.IsCapacityHolding(Status)
                    && Status != TransportOrderStatus.Planned.Id
                    && Status != TransportOrderStatus.InProgress.Id)
                {
                    SetStatus(TransportOrderStatus.Planned);
                }

                return;
            }

            if (Status == TransportOrderStatus.Planned.Id)
            {
                SetStatus(TransportOrderStatus.Unplanned);
            }
        }

        public void AddLocation(TransportOrderLocationEntity location)
        {
            ArgumentNullException.ThrowIfNull(location);
            _locations.Add(location);
        }
    }

    public class TransportOrderLocationEntity
    {
        protected TransportOrderLocationEntity()
        {
        }

        public TransportOrderLocationEntity(Guid orderId, int sequence, TransportOrderLocationType type)
        {
            ArgumentNullException.ThrowIfNull(type);

            OrderId = orderId;
            Sequence = sequence;
            Type = type.Id;
        }

        public int LocationId { get; private set; }
        public Guid OrderId { get; private set; }
        public int Sequence { get; private set; }
        public int Type { get; private set; }
        public DateTimeOffset? StartDate { get; private set; }
        public DateTimeOffset? EndDate { get; private set; }

        public void SetWindow(DateTimeOffset? start, DateTimeOffset? end)
        {
            StartDate = start?.ToUniversalTime();
            EndDate = end?.ToUniversalTime();
        }
    }
}
