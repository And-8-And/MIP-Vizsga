using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MIP_Vizsga
{
    public class Payment
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public double Amount { get; set; }
        public string Method { get; set; }

        public Order Order { get; set; }
    }
}
