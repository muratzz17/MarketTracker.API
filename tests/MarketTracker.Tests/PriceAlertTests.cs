using MarketTracker.Domain.Entities;
using MarketTracker.Domain.Enums;

namespace MarketTracker.Tests;

// Domain iş kuralı: alarm hangi fiyatta çalar?
public class PriceAlertTests
{
    [Theory]
    [InlineData(AlertDirection.Above, 320, 319.99, false)] // hedefin altında → çalmaz
    [InlineData(AlertDirection.Above, 320, 320, true)]     // tam hedef → çalar
    [InlineData(AlertDirection.Above, 320, 325, true)]     // üstünde → çalar
    [InlineData(AlertDirection.Below, 300, 300.01, false)] // hedefin üstünde → çalmaz
    [InlineData(AlertDirection.Below, 300, 300, true)]
    [InlineData(AlertDirection.Below, 300, 290, true)]
    public void IsTriggeredBy_YoneGoreDogruCalismali(AlertDirection direction, double target, double price, bool expected)
    {
        var alert = new PriceAlert { Direction = direction, TargetPrice = (decimal)target, IsActive = true };

        Assert.Equal(expected, alert.IsTriggeredBy((decimal)price));
    }

    [Fact]
    public void CalmisAlarm_TekrarCalmamali()
    {
        var alert = new PriceAlert { Direction = AlertDirection.Above, TargetPrice = 100 };

        alert.MarkTriggered(DateTime.UtcNow);

        Assert.False(alert.IsActive);
        Assert.NotNull(alert.TriggeredAt);
        Assert.False(alert.IsTriggeredBy(150)); // artık aktif değil
    }
}
