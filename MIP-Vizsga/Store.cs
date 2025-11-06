using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MIP_Vizsga
{
    public class Store
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Currency { get; set; }

        public string AddressLine1 { get; set; }
        public string City { get; set; }
        public string Country { get; set; }
        public string Zip { get; set; }

        public List<Employee> Employees { get; set; } = new List<Employee>();
    }
}
