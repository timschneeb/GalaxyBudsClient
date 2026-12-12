using System.Collections.Generic;
using GalaxyBudsClient.Model.Constants;

namespace GalaxyBudsClient.Model.Specifications.Touch;

public class BudsOnTouchMap : ITouchMap
{
    // The desktop control sets the same option on both earbuds.
    public Dictionary<TouchOptions, byte> LookupTable => new()
    {
        { TouchOptions.Off, 0 },
        { TouchOptions.Volume, 6 }
    };
}
