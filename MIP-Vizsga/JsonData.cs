using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MIP_Vizsga
{
    public class RootObject
    {
        public Store store { get; set; }
        public List<Author> authors { get; set; }
        public List<Book> books { get; set; }
        public List<Order> orders { get; set; }
        public List<Payment> payments { get; set; }
    }
}
