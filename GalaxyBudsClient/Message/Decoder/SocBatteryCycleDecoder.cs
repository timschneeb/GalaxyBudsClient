using System;
using System.Linq;
using GalaxyBudsClient.Generated.Model.Attributes;

namespace GalaxyBudsClient.Message.Decoder;

[MessageDecoder(MsgIds.SOC_BATTERY_CYCLE)]
public class SocBatteryCycleDecoder : BaseMessageDecoder
{
    public long LeftCycles { get; }
    public long RightCycles { get; }
    
    /// <summary>
    /// The earbuds recommend a replacement above this number in their own battery test
    /// </summary>
    public const int MaximumCycles = 400;

    public bool IsLeftBatteryBad { get; }
    public bool IsRightBatteryBad { get; }
    
    public SocBatteryCycleDecoder(SppMessage msg) : base(msg)
    {
        LeftCycles = BitConverter.ToInt64(msg.Payload.Take(8).Reverse().ToArray()) / 10000;
        RightCycles = BitConverter.ToInt64(msg.Payload.TakeLast(8).Reverse().ToArray()) / 10000;
        
        IsLeftBatteryBad = LeftCycles > MaximumCycles;
        IsRightBatteryBad = RightCycles > MaximumCycles;
    }
}