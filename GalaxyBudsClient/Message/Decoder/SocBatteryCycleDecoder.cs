using System;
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
    /// later models have their own battery test in the firmware.
    /// </summary>
    public int MaximumCycles => TargetModel == Models.BudsPlus ? 150 : 400;

    public bool IsLeftBatteryBad { get; }
    public bool IsRightBatteryBad { get; }
    
    public SocBatteryCycleDecoder(SppMessage msg) : base(msg)
    {
        LeftCycles = BitConverter.ToInt64(msg.Payload.Take(8).Reverse().ToArray()) / 10000;
        RightCycles = BitConverter.ToInt64(msg.Payload.TakeLast(8).Reverse().ToArray()) / 10000;
        
        IsLeftBatteryBad = LeftCycles >= MaximumCycles;
        IsRightBatteryBad = RightCycles >= MaximumCycles;
    }
}