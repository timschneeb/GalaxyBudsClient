using System;
using GalaxyBudsClient.Generated.Model.Attributes;
using GalaxyBudsClient.Model.Constants;
using GalaxyBudsClient.Model.Specifications;

namespace GalaxyBudsClient.Message.Encoder;

[MessageEncoder(MsgIds.BUDS_LIGHTING_SYNC)]
public class BudsLightingSyncEncoder : BaseMessageEncoder
{
    public bool Enabled { get; init; }

    public override SppMessage Encode()
    {
        if (!DeviceSpec.Supports(Features.BudsLighting))
        {
            throw new NotSupportedException($"{TargetModel} does not support blade lighting control");
        }

        return new SppMessage(MsgIds.BUDS_LIGHTING_SYNC, MsgTypes.Request,
            [(byte)(Enabled ? 1 : 0)], TargetModel);
    }
}
