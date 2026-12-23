using FluentAssertions;
using GalaxyBudsClient.Message;
using GalaxyBudsClient.Model;
using GalaxyBudsClient.Model.Constants;

namespace GalaxyBudsClient.Tests;

[TestFixture, Description("Packets can arrive in several pieces"), TestOf(typeof(SppMessage))]
public class SplitPacketTests
{
    private static byte[] Packet(Models model, bool alternative, params byte[] payload) =>
        new SppMessage(MsgIds.BATTERY_TYPE, MsgTypes.Response, payload, model).Encode(alternative);

    [TestCase(Models.Buds, false)]
    [TestCase(Models.Buds4Pro, false)]
    [TestCase(Models.Buds4Pro, true)]
    public void DecodeRawChunk_KeepsIncompletePacketForNextRead(Models model, bool alternative)
    {
        var first = Packet(model, alternative, 1, 2, 3);
        var second = Packet(model, alternative, 4, 5, 6, 7);

        for (var split = 1; split < second.Length; split++)
        {
            List<byte> buffer = [..first, ..second[..split]];

            SppMessage.DecodeRawChunk(buffer, model, alternative)
                .Should().ContainSingle().Which.Payload.Should().Equal(1, 2, 3);
            buffer.Should().Equal(second[..split]);

            buffer.AddRange(second[split..]);
            SppMessage.DecodeRawChunk(buffer, model, alternative)
                .Should().ContainSingle().Which.Payload.Should().Equal(4, 5, 6, 7);
            buffer.Should().BeEmpty();
        }
    }

    [TestCase(0x55)]
    [TestCase((byte)MsgConstants.Som)]
    public void DecodeRawChunk_SkipsBrokenPacketBeforeIncompleteOne(byte brokenValue)
    {
        var broken = Packet(Models.Buds4Pro, false, 1, 2, 3);
        broken[5] = brokenValue;
        var next = Packet(Models.Buds4Pro, false, 4, 5, 6);
        List<byte> buffer = [..broken, ..next[..5]];

        SppMessage.DecodeRawChunk(buffer, Models.Buds4Pro, false).Should().BeEmpty();
        buffer.Should().Equal(next[..5]);
    }

    [Test]
    public void DecodeRawChunk_StillRejectsBrokenPacket()
    {
        var broken = Packet(Models.Buds4Pro, false, 1, 2, 3);
        broken[5] = 0x55;

        var decode = () => SppMessage.DecodeRawChunk([..broken], Models.Buds4Pro, false).ToList();
        decode.Should().Throw<InvalidPacketException>();
    }

    [TestCase(Models.Buds, false, (byte)MsgConstants.LegacySom)]
    [TestCase(Models.Buds4Pro, false, (byte)MsgConstants.Som)]
    [TestCase(Models.Buds4Pro, true, (byte)MsgConstants.SmepSom)]
    public void DecodeRawChunk_KeepsIncompletePacketWithSomInPayloadAfterBrokenOne(Models model, bool alternative, byte som)
    {
        var broken = Packet(model, alternative, 1, 2, 3);
        broken[5] = 0x55;
        var next = Packet(model, alternative, som, 5, 6);
        List<byte> buffer = [..broken, ..next[..5]];

        SppMessage.DecodeRawChunk(buffer, model, alternative).Should().BeEmpty();
        buffer.Should().Equal(next[..5]);

        buffer.AddRange(next[5..]);
        SppMessage.DecodeRawChunk(buffer, model, alternative)
            .Should().ContainSingle().Which.Payload.Should().Equal(som, 5, 6);
        buffer.Should().BeEmpty();
    }

    [Test]
    public void DecodeRawChunk_KeepsIncompletePacketWithSomInPayloadAfterGarbage()
    {
        var next = Packet(Models.Buds4Pro, false, (byte)MsgConstants.Som, 5, 6);
        List<byte> buffer = [0x00, ..next[..5]];

        SppMessage.DecodeRawChunk(buffer, Models.Buds4Pro, false).Should().BeEmpty();
        buffer.Should().Equal(next[..5]);
    }

    [Test]
    public void DecodeRawChunk_SkipsWholeBrokenPacketWhenPayloadContainsSom()
    {
        var broken = Packet(Models.Buds4Pro, false, 1, 2, 3);
        broken[5] = (byte)MsgConstants.Som;
        var next = Packet(Models.Buds4Pro, false, 4, 5, 6);
        List<byte> buffer = [..broken, ..next];

        SppMessage.DecodeRawChunk(buffer, Models.Buds4Pro, false)
            .Should().ContainSingle().Which.Payload.Should().Equal(4, 5, 6);
        buffer.Should().BeEmpty();
    }

    [Test]
    public void DecodeRawChunk_ReturnsPacketsInFrontOfBrokenOne()
    {
        var broken = Packet(Models.Buds4Pro, false, 7, 8, 9);
        broken[5] = 0x55;
        List<byte> buffer = [..Packet(Models.Buds4Pro, false, 1, 2, 3), ..Packet(Models.Buds4Pro, false, 4, 5, 6), ..broken];

        var received = new List<byte[]>();
        var decode = () =>
        {
            foreach (var message in SppMessage.DecodeRawChunk(buffer, Models.Buds4Pro, false))
                received.Add(message.Payload);
        };

        decode.Should().Throw<InvalidPacketException>();
        received.Should().BeEquivalentTo(new byte[][] { [1, 2, 3], [4, 5, 6] }, o => o.WithStrictOrdering());
        buffer.Should().Equal(broken);
    }
}
