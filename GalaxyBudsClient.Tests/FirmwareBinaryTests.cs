using System.Buffers.Binary;
using FluentAssertions;
using GalaxyBudsClient.Model.Firmware;
using GalaxyBudsClient.Utils;

namespace GalaxyBudsClient.Tests;

[TestFixture, TestOf(typeof(FirmwareBinary))]
public class FirmwareBinaryTests
{
    private const int HeaderSize = 12;
    private const int SegmentEntrySize = 16;

    private static byte[] CreateFirmware(params byte[][] segments)
    {
        var position = HeaderSize + SegmentEntrySize * segments.Length;
        var data = new byte[position + segments.Sum(x => x.Length) + 4];
        Write(0, unchecked((int)FirmwareBinary.FotaBinMagic));
        Write(4, data.Length);
        Write(8, segments.Length);

        for (var i = 0; i < segments.Length; i++)
        {
            var entry = HeaderSize + SegmentEntrySize * i;
            Write(entry, i + 1);
            Write(entry + 4, (int)Crc32.Compute(segments[i]));
            Write(entry + 8, position);
            Write(entry + 12, segments[i].Length);
            segments[i].CopyTo(data, position);
            position += segments[i].Length;
        }
        return data;

        void Write(int offset, int value) => BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(offset), value);
    }

    private static void ShouldBeCorrupted(byte[] data)
    {
        var parse = () => new FirmwareBinary(data, "test", false);
        parse.Should().Throw<FirmwareParseException>()
            .Which.ErrorCode.Should().Be(FirmwareParseException.ErrorCodes.Corrupted);
    }

    [Test]
    public void Crc32_MatchesReferenceValue() =>
        Crc32.Compute("123456789"u8).Should().Be(0xCBF43926);

    [Test]
    public void IntactFileIsAccepted()
    {
        var binary = new FirmwareBinary(CreateFirmware([1, 2, 3, 4], [5, 6, 7]), "test", false);
        binary.Segments.Select(x => x.RawData).Should().BeEquivalentTo(new byte[][] { [1, 2, 3, 4], [5, 6, 7] });
    }

    [Test]
    public void ChangedSegmentIsRejected()
    {
        var data = CreateFirmware([1, 2, 3, 4], [5, 6, 7]);
        data[^5] ^= 1;
        ShouldBeCorrupted(data);
    }

    [Test]
    public void TruncatedFileIsRejected() =>
        ShouldBeCorrupted(CreateFirmware([1, 2, 3, 4], [5, 6, 7])[..^2]);

    [Test]
    public void SegmentOutsideOfFileIsRejected()
    {
        var data = CreateFirmware([1, 2, 3, 4]);
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(HeaderSize + 8), data.Length + 100);
        ShouldBeCorrupted(data);
    }
}
