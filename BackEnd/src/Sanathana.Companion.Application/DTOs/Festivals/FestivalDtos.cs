namespace Sanathana.Companion.Application.DTOs.Festivals;

public class FestivalDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Year { get; set; }
    public DateOnly Date { get; set; }
    public List<Guid> RegionIds { get; set; } = new();
    public List<string> RegionNames { get; set; } = new();
    public bool IsActive { get; set; }
    public bool ShowGreeting { get; set; }
}

public class CreateFestivalDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Year { get; set; }
    public DateOnly Date { get; set; }
    public List<Guid> RegionIds { get; set; } = new();
    public bool IsActive { get; set; } = true;
    public bool ShowGreeting { get; set; } = true;
}

public class UpdateFestivalDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Year { get; set; }
    public DateOnly Date { get; set; }
    public List<Guid> RegionIds { get; set; } = new();
    public bool IsActive { get; set; } = true;

    /// <summary>Null, from an app older than the setting, leaves it as it is rather than switching it back on.</summary>
    public bool? ShowGreeting { get; set; }
}

public class UpdateFestivalStatusDto
{
    public bool IsActive { get; set; }
}
