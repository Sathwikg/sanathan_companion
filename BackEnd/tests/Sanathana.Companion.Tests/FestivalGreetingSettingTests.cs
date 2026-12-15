using Sanathana.Companion.Application.DTOs.Festivals;
using Sanathana.Companion.Application.Services;
using Sanathana.Companion.Application.Validators;

namespace Sanathana.Companion.Tests;

/// <summary>The Festivals master's "Greeting Popup" switch: on unless an administrator turns it off.</summary>
public class FestivalGreetingSettingTests
{
    private static FestivalService Service(TestHarness harness)
        => new(harness.UnitOfWork, new CreateFestivalValidator(), new UpdateFestivalValidator());

    private static UpdateFestivalDto Edit(FestivalDto f, bool? showGreeting) => new()
    {
        Name = f.Name, Description = f.Description, Year = f.Year, Date = f.Date,
        RegionIds = f.RegionIds, IsActive = f.IsActive, ShowGreeting = showGreeting
    };

    [Fact]
    public async Task It_is_on_for_a_new_festival_and_can_be_switched_off_and_on()
    {
        using var harness = new TestHarness();
        var service = Service(harness);
        var id = await service.CreateAsync(new CreateFestivalDto { Name = "QuietTest", Year = 2030, Date = new DateOnly(2030, 1, 2) });
        Assert.True((await service.GetByIdAsync(id))!.ShowGreeting);

        await service.UpdateAsync(id, Edit((await service.GetByIdAsync(id))!, showGreeting: false));
        var quiet = (await service.GetByIdAsync(id))!;
        Assert.False(quiet.ShowGreeting);
        Assert.True(quiet.IsActive);      // quiet, not gone: the calendar still has it

        await service.UpdateAsync(id, Edit(quiet, showGreeting: true));
        Assert.True((await service.GetByIdAsync(id))!.ShowGreeting);
    }

    [Fact]
    public async Task An_app_that_does_not_know_the_setting_leaves_it_alone()
    {
        using var harness = new TestHarness();
        var service = Service(harness);
        var id = await service.CreateAsync(new CreateFestivalDto
        {
            Name = "QuietTest", Year = 2030, Date = new DateOnly(2030, 1, 2), ShowGreeting = false
        });

        await service.UpdateAsync(id, Edit((await service.GetByIdAsync(id))!, showGreeting: null));

        Assert.False((await service.GetByIdAsync(id))!.ShowGreeting);
    }
}
