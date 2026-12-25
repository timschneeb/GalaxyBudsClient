using System;
using System.Collections.Generic;
using System.Linq;
using GalaxyBudsClient.Generated.Model.Attributes;
using GalaxyBudsClient.Model.Constants;

namespace GalaxyBudsClient.Message.Decoder;

[MessageDecoder(MsgIds.SOC_BATTERY_CYCLE)]
public class SocBatteryCycleDecoder : BaseMessageDecoder
{
    public long LeftCycles { get; }
    public long RightCycles { get; }
    
    /// <summary>
    /// Samsung recommends to check or replace the battery from here on: the official app does it for Buds+,
    /// Buds2 Pro and later have their own battery test in the firmware. There is no limit for the models in between.
    /// </summary>
    public int? MaximumCycles => TargetModel switch
    {
        Models.BudsPlus => 150,
        Models.BudsLive or Models.BudsPro or Models.Buds2 => null,
        Models.BudsCore => 1000,
        _ => 400
    };

    public bool IsLeftBatteryBad { get; }
    public bool IsRightBatteryBad { get; }
    
    public SocBatteryCycleDecoder(SppMessage msg) : base(msg)
    {
        LeftCycles = ReadCycles(msg.Payload.Take(8));
        RightCycles = ReadCycles(msg.Payload.TakeLast(8));
        
        IsLeftBatteryBad = LeftCycles >= MaximumCycles;
        IsRightBatteryBad = RightCycles >= MaximumCycles;
    }

    private long ReadCycles(IEnumerable<byte> value)
    {
        // Only Buds Core send it in little endian
        if (TargetModel != Models.BudsCore)
            value = value.Reverse();
        return BitConverter.ToInt64(value.ToArray()) / 10000;
    }
}