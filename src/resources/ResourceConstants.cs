using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Unicorn;

namespace Njord
{
    public static class ResourceConstants
    {
        public static StringID Money;
        public static StringID Debt;

        public static void Init(StringRegistry registry)
        {
            Money = registry.GetId("resource_money");
            Debt = registry.GetId("resource_debt");
        }
    }
}
