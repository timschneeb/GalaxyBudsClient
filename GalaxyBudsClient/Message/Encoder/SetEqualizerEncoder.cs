using System;
using GalaxyBudsClient.Generated.Model.Attributes;
using GalaxyBudsClient.Model.Constants;

namespace GalaxyBudsClient.Message.Encoder;

[MessageEncoder(MsgIds.EQUALIZER)]
public class SetEqualizerEncoder : BaseMessageEncoder
{
    public bool IsEnabled { get; init; }
    public int Preset { get; init; }
    private bool DolbyMode { get; } = false; // Unused

    // Presets are zero-based in the client. Wire mode 0 is flat, custom is 6 on U600 and 7 on Buds3/4.
    internal static int CustomPresetFor(Models model) => model == Models.BudsOn ? 5 : 6;
    
    public override SppMessage Encode()
    {
        byte[] payload;
        
        // Dolby mode has no effect on the Buds+/Live/Pro
        if (TargetModel == Models.Buds)
        {
            var rawPreset = Preset;
            if (!DolbyMode)
                rawPreset += 5;

            payload = [Convert.ToByte(IsEnabled), (byte)rawPreset];
        }
        else
        {
            payload = [!IsEnabled ? (byte) 0 : Convert.ToByte(Preset + 1)];
        }
        
        return new SppMessage(MsgIds.EQUALIZER, MsgTypes.Request, payload, TargetModel);
    }
}
