using MarketTracker.Application.Alerts;
using MarketTracker.Application.Common.Exceptions;
using MarketTracker.Domain.Enums;
using MarketTracker.Infrastructure.Alerts;

namespace MarketTracker.Tests;

public class AlertServiceTests
{
    private static readonly StaticPriceService Prices = new(new() { ["THYAO.IS"] = (314m, "TRY") });

    [Theory]
    [InlineData(320, AlertDirection.Above)] // şu anki fiyattan yüksek → üstüne çıkınca
    [InlineData(300, AlertDirection.Below)] // düşük → altına düşünce
    public async Task Create_YonOtomatikBelirlenmeli(double target, AlertDirection expected)
    {
        var service = new AlertService(TestDb.Create(), new FakeCurrentUser(), Prices);

        var alert = await service.CreateAsync(new CreateAlertRequest("thyao.is", (decimal)target));

        Assert.Equal(expected, alert.Direction);
        Assert.Equal("THYAO.IS", alert.Symbol);
        Assert.True(alert.IsActive);
    }

    [Theory]
    [InlineData(314)]     // şu anki fiyatla aynı
    [InlineData(31.4)]    // 10 kat düşük (yazım hatası?)
    [InlineData(3140)]    // 10 kat yüksek
    [InlineData(0)]       // geçersiz
    public async Task Create_MantiksizHedef_BadRequestFirlatmali(double target)
    {
        var service = new AlertService(TestDb.Create(), new FakeCurrentUser(), Prices);

        await Assert.ThrowsAsync<BadRequestException>(() =>
            service.CreateAsync(new CreateAlertRequest("THYAO.IS", (decimal)target)));
    }

    [Fact]
    public async Task Get_StatusFiltresiCalismali_VeBaskasininAlarmiSilinememeli()
    {
        var db = TestDb.Create();
        var murat = new AlertService(db, new FakeCurrentUser(1), Prices);
        var ayse = new AlertService(db, new FakeCurrentUser(2), Prices);

        var alert = await murat.CreateAsync(new CreateAlertRequest("THYAO.IS", 320));

        Assert.Single(await murat.GetAsync("active", null));
        Assert.Empty(await murat.GetAsync("triggered", null));
        Assert.Empty(await ayse.GetAsync(null, null)); // Ayşe Murat'ın alarmını görmez

        await Assert.ThrowsAsync<NotFoundException>(() => ayse.DeleteAsync(alert.Id));
    }
}
