using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MIP_Vizsga
{
    public class Order
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public bool Paid { get; set; }

        public Customer Customer { get; set; }
        public List<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
        public List<Payment> Payments { get; set; } = new List<Payment>();
    }
}
