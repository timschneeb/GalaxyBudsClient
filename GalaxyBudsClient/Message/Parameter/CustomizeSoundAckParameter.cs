using System.IO;
using GalaxyBudsClient.Model.Attributes;
using GalaxyBudsClient.Model.Constants;

namespace GalaxyBudsClient.Message.Parameter;

public class CustomizeSoundAckParameter : MessageAsDictionary, IAckParameter
{
    public bool CustomizeSoundOn { get; }
    public byte LeftLevel { get; }
    public byte RightLevel { get; }
    [Device(Models.Buds4Pro, Selector.NotEqual)]
    public byte Tone { get; }
    [Device(Models.Buds4Pro)]
    public byte Beamforming { get; }
    public bool ConversationBoost { get; }
    public byte NoiseReductionLevel { get; }

    public CustomizeSoundAckParameter(BinaryReader reader, Models? model = null)
    {
        TargetModel = model ?? TargetModel;
        try {
            CustomizeSoundOn = reader.ReadBoolean();
            LeftLevel = reader.ReadByte();
            RightLevel = reader.ReadByte();
            if (TargetModel == Models.Buds4Pro)
            {
                Beamforming = reader.ReadByte();
                ConversationBoost = reader.ReadByte() == 1;
            }
            else
            {
                Tone = reader.ReadByte();
                ConversationBoost = reader.ReadBoolean();
            }
            NoiseReductionLevel = reader.ReadByte();
        }
        catch (EndOfStreamException) {
        }
    }
}
