using System;
using System.Collections.Generic;

namespace MebelOrgApp.Models
{
    public class Order
    {
        public int OrderId { get; set; }
        public DateTime OrderDate { get; set; }
        public DateTime DeliveryDate { get; set; }
        public int PickupCode { get; set; }
        public int OrderStatusId { get; set; }
        public string StatusName { get; set; }
        public int ClientId { get; set; }
        public string ClientFullName { get; set; }
        public int PickupPointId { get; set; }
        public string PickupAddress { get; set; }

        public List<OrderItem> Items { get; set; } = new List<OrderItem>();
    }
}
