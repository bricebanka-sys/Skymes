using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Core.Extensions;

public static class Money
{
    public static long ToCents(decimal dollars)
    {
        return (long)Math.Round(dollars * 100m, MidpointRounding.AwayFromZero);
    }

    public static decimal FromCents(long cents)
    {
        return cents / 100m;
    }

    public static long PercentOfCents(long cents, decimal percent)
    {
        return (long)Math.Floor(cents * (percent / 100m));
    }
}

