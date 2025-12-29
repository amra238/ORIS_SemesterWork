using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace YProtocol.Serialization
{
    [AttributeUsage(AttributeTargets.Property)]
    public class YFieldAttribute : Attribute
    {
        public int Order { get; }
        public YFieldAttribute(int order) => Order = order;
    }
}