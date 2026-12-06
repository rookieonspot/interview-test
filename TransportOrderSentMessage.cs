using SpotGo.Services.Messaging.Abstraction;

namespace SpotGo.Services.Messaging.Messages
{
    public class TransportOrderSentMessage : IMessage
    {
        public TransportOrderSentMessage()
        {
            Id = Guid.NewGuid().ToString();
        }

        public string Id { get; set; }
        public Guid CompanyId { get; set; }
        public Guid OrderId { get; set; }
        public string VehiclePlate { get; set; }
        public string SentByUserId { get; set; }
    }
}
