using System;
using System.Collections.Generic;

namespace GlobusApp.Models;

public partial class Tour
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public int CountryId { get; set; }

    public int Duration { get; set; }

    public DateOnly StartDate { get; set; }

    public int Price { get; set; }

    public int BusId { get; set; }

    public int SeatsNotTaken { get; set; }

    public string ImageName { get; set; } = null!;
    public string ImagePath => $"Images/{ImageName}";

    public virtual ICollection<Application> Applications { get; set; } = new List<Application>();

    public virtual BusType Bus { get; set; } = null!;

    public virtual Country Country { get; set; } = null!;
}
