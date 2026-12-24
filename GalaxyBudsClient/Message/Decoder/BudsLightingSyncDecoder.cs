namespace GalaxyBudsClient.Message.Decoder;

public enum BudsLightingState : byte
{
    Off = 0,
    On = 1,
    LowBattery = 2,
    LowBatteryCritical = 3,
    Unknown = 0xFF
}

public class BudsLightingSyncDecoder : BaseMessageDecoder
{
    public byte RawState { get; }
    public BudsLightingState State { get; }

    public BudsLightingSyncDecoder(SppMessage msg) : base(msg)
    {
        RawState = msg.Payload.Length > 0 ? msg.Payload[0] : (byte)BudsLightingState.Unknown;
        State = RawState switch
        {
            (byte)BudsLightingState.Off => BudsLightingState.Off,
            (byte)BudsLightingState.On => BudsLightingState.On,
            (byte)BudsLightingState.LowBattery => BudsLightingState.LowBattery,
            (byte)BudsLightingState.LowBatteryCritical => BudsLightingState.LowBatteryCritical,
            _ => BudsLightingState.Unknown
        };
    }
}
