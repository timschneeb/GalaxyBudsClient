using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using GalaxyBudsClient.Message.Decoder;
using GalaxyBudsClient.Message.Encoder;
using GalaxyBudsClient.Model;
using GalaxyBudsClient.Model.Constants;
using GalaxyBudsClient.Model.Specifications;
using GalaxyBudsClient.Platform;
using GalaxyBudsClient.Scripting;
using GalaxyBudsClient.Utils;
using Sentry;
using Serilog;

namespace GalaxyBudsClient.Message;

public partial class SppMessage(
    MsgIds id = MsgIds.UNKNOWN_0, 
    MsgTypes type = MsgTypes.Request,
    byte[]? payload = null, 
    Models? model = null)
{
    private const int CrcSize = 2;
    private const int MsgIdSize = 1;
    private const int SomSize = 1;
    private const int EomSize = 1;
    private const int TypeSize = 1;
    private const int BytesSize = 1;

    public MsgTypes Type { set; get; } = type;
    public MsgIds Id { set; get; } = id;
    public int Size => MsgIdSize + Payload.Length + CrcSize;
    public int TotalPacketSize => SomSize + TypeSize + BytesSize + MsgIdSize + Payload.Length + CrcSize + EomSize;
    public byte[] Payload { set; get; } = payload ?? [];
    public int Crc16 { private set; get; }
        
    /* No Buds support at the moment */
    public bool IsFragment { set; get; }

    public Models TargetModel => model ?? BluetoothImpl.Instance.CurrentModel;

    public static BaseMessageEncoder? CreateEncoder(MsgIds msgId) => CreateNewEncoder(msgId);
    
    public BaseMessageDecoder? CreateDecoder()
    {
        // A short status must never replace the cached settings used for multi-field requests.
        if (TargetModel == Models.BudsOn &&
            (Id == MsgIds.STATUS_UPDATED && Payload.Length < 8 ||
             Id == MsgIds.EXTENDED_STATUS_UPDATED && Payload.Length < 57))
            return null;

        // 0x8E is TAP_TEST_MODE_EVENT on older models and BUDS_LIGHTING_SYNC on Buds3 Pro.
        var decoder = Id == MsgIds.BUDS_LIGHTING_SYNC && TargetModel == Models.Buds3Pro
            ? new BudsLightingSyncDecoder(this)
            : CreateNewDecoder(this);
        if (decoder == null) 
            return null;
                
        SentrySdk.ConfigureScope(scope =>
        {
            scope.SetTag("msg-data-available", "true");
            scope.SetExtra("msg-type", Type.ToString());
            scope.SetExtra("msg-id", Id);
            scope.SetExtra("msg-size", Size);
            scope.SetExtra("msg-total-size", TotalPacketSize);
            scope.SetExtra("msg-crc16", Crc16);
            scope.SetExtra("msg-payload", HexUtils.Dump(Payload, 512, false, false, false));
        });
            
        foreach (var hook in ScriptManager.Instance.DecoderHooks)
        {
            hook.OnDecoderCreated(this, ref decoder);
        }
        return decoder;
    }

    public byte[] Encode(bool alternative)
    {
        var spec = DeviceSpecHelper.FindByModel(TargetModel) ?? throw new InvalidOperationException();
        var specSom = alternative ? (byte)MsgConstants.SmepSom : spec.StartOfMessage;
        var specEom = alternative ? (byte)MsgConstants.SmepEom : spec.EndOfMessage;

        using var stream = new MemoryStream(TotalPacketSize);
        using var writer = new BinaryWriter(stream);
        writer.Write(specSom);
            
        if (spec.Supports(Features.SppLegacyMessageHeader))
        {
            writer.Write((byte)Type);
            writer.Write((byte)Size);
        }
        else
        {
            /* Generate header */
            var header = BitConverter.GetBytes((short)Size);
            Debug.Assert(header.Length == 2);
            
            if (IsFragment) {
                header[1] = (byte) (header[1] | 32);
            }
            if (Type == MsgTypes.Response) {
                header[1] = (byte) (header[1] | 16);
            }
            
            writer.Write(header);
        }

        writer.Write((byte)Id);
        writer.Write(Payload);
        writer.Write(Utils.Crc16.crc16_ccitt(Id, Payload));
        writer.Write(specEom);
        
        return stream.ToArray();
    }

    /**
      * Static "constructors"
      */
    public static SppMessage Decode(byte[] raw, Models model, bool alternative)
    {
        try
        {
            var spec = DeviceSpecHelper.FindByModel(model) ?? throw new InvalidOperationException();
            
            var draft = new SppMessage(model: model);
            var specSom = alternative ? (byte)MsgConstants.SmepSom : spec.StartOfMessage;
            var specEom = alternative ? (byte)MsgConstants.SmepEom : spec.EndOfMessage;

            using var stream = new MemoryStream(raw);
            using var reader = new BinaryReader(stream);

            if (raw.Length < 6)
                throw new InvalidPacketException(InvalidPacketException.ErrorCodes.TooSmall,
                    "At least 6 bytes are required");

            if (reader.ReadByte() != specSom)
                throw new InvalidPacketException(InvalidPacketException.ErrorCodes.Som, "Invalid SOM byte");

            int size;
            if (!alternative && spec.Supports(Features.SppLegacyMessageHeader))
            {
                draft.Type = (MsgTypes)Convert.ToInt32(reader.ReadByte());
                size = Convert.ToInt32(reader.ReadByte());
            }
            else
            {
                var header = reader.ReadInt16();
                draft.IsFragment = (header & 0x2000) != 0;
                draft.Type = (header & 0x1000) != 0 ? MsgTypes.Request : MsgTypes.Response;
                size = header & 0x3FF;
            }

            draft.Id = (MsgIds)reader.ReadByte();

            // Subtract Id and CRC from size
            var payloadSize = size - 3;
            if (payloadSize < 0)
            {
                payloadSize = 0;
                size = 3;
            }

            var payload = new byte[payloadSize];
            var crcData = new byte[size];
            crcData[0] = (byte)draft.Id;

            for (var i = 0; i < payloadSize; i++)
            {
                payload[i] = crcData[i + 1] = reader.ReadByte();
            }

            var crc1 = reader.ReadByte();
            var crc2 = reader.ReadByte();
            crcData[^2] = crc2;
            crcData[^1] = crc1;

            draft.Payload = payload;
            draft.Crc16 = Utils.Crc16.crc16_ccitt(crcData);

            if (size != draft.Size)
                throw new InvalidPacketException(InvalidPacketException.ErrorCodes.SizeMismatch, "Invalid size");
            if (draft.Crc16 != 0)
                throw new InvalidPacketException(InvalidPacketException.ErrorCodes.Checksum, "Invalid checksum");
            if (reader.ReadByte() != specEom)
                throw new InvalidPacketException(InvalidPacketException.ErrorCodes.Eom, "Invalid EOM byte");

            return draft;
        }
        catch (IndexOutOfRangeException)
        {
            throw new InvalidPacketException(InvalidPacketException.ErrorCodes.OutOfRange, "Index was out of range");
        }
        catch (OverflowException)
        {
            throw new InvalidPacketException(InvalidPacketException.ErrorCodes.Overflow,
                "Overflow. Update your firmware!");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error while decoding message");
            throw new InvalidPacketException(InvalidPacketException.ErrorCodes.OutOfRange, ex.Message);
        }
    }

    private static int GetDeclaredPacketSize(List<byte> data, bool legacyHeader)
    {
        var size = legacyHeader ? data[2] : (data[1] | data[2] << 8) & 0x3FF;
        return SomSize + TypeSize + BytesSize + Math.Max(size, MsgIdSize + CrcSize) + EomSize;
    }

    private static int FindNextSom(List<byte> data, byte som)
    {
        for (var i = 1; i < data.Count; i++)
        {
            if (data[i] == som)
                return i;
        }

        return 0;
    }

    private static bool IsIncomplete(List<byte> data, byte som, bool legacyHeader)
    {
        if (data.Count == 0 || data[0] != som)
            return false;
        if (data.Count < SomSize + TypeSize + BytesSize)
            return true;

        return data.Count < GetDeclaredPacketSize(data, legacyHeader);
    }

    /// <summary>
    /// Returns each packet as soon as it is decoded, so packets in front of broken data are not lost
    /// when this throws an <see cref="InvalidPacketException"/>.
    /// </summary>
    public static IEnumerable<SppMessage> DecodeRawChunk(List<byte> incomingData, Models model, bool alternative)
    {
        var spec = DeviceSpecHelper.FindByModel(model) ?? throw new InvalidOperationException();
        var specSom = alternative ? (byte)MsgConstants.SmepSom : spec.StartOfMessage;
        var legacyHeader = !alternative && spec.Supports(Features.SppLegacyMessageHeader);
        var failCount = 0;
        
        do
        {
            // Wait for the rest of an incomplete packet. SOM bytes can occur in payloads,
            // so scanning ahead for another SOM cannot safely distinguish a split packet
            // from a stray SOM byte left behind by a broken one.
            if (IsIncomplete(incomingData, specSom, legacyHeader))
                break;

            int msgSize;
            SppMessage? decoded = null;
            var raw = incomingData.ToArray();

            try
            {
                foreach (var hook in ScriptManager.Instance.RawStreamHooks)
                {
                    hook.OnRawDataAvailable(ref raw);
                }

                var msg = Decode(raw, model, alternative);
                msgSize = msg.TotalPacketSize;

                Log.Verbose(">> Incoming: {Msg}", msg);
                    
                foreach (var hook in ScriptManager.Instance.MessageHooks)
                {
                    hook.OnMessageAvailable(ref msg);
                }

                decoded = msg;
            }
            catch (InvalidPacketException e)
            {
                SentrySdk.AddBreadcrumb($"{e.ErrorCode}: {e.Message}", "spp", level: BreadcrumbLevel.Warning);
                Log.Error("{Code}: {Msg}", e.ErrorCode, e.Message);
                if (e.ErrorCode is InvalidPacketException.ErrorCodes.Overflow
                    or InvalidPacketException.ErrorCodes.OutOfRange)
                {
                    SentrySdk.ConfigureScope(scope =>
                    {
                        scope.SetTag("raw-data-available", "true");
                        scope.SetExtra("raw-data", HexUtils.Dump(raw, 512, false, false, false));
                    });
                    SentrySdk.CaptureException(e);
                }
                    
                // Attempt to remove broken message, otherwise skip data block
                if (incomingData.Count >= SomSize + TypeSize + BytesSize && incomingData[0] == specSom)
                {
                    var declaredSize = GetDeclaredPacketSize(incomingData, legacyHeader);

                    // The packet is complete but invalid. Leave it in the buffer so the caller
                    // sees the error and can reconnect.
                    if (incomingData.Count == declaredSize)
                        throw;

                    // Skip the whole broken packet. Searching its payload for the next SOM
                    // could match a payload byte equal to SOM and cut the next packet in half.
                    if (incomingData.Count > declaredSize && incomingData[declaredSize] == specSom)
                        msgSize = declaredSize;
                    else
                        msgSize = FindNextSom(incomingData, specSom);
                }
                else
                {
                    msgSize = FindNextSom(incomingData, specSom);
                }
                    
                if (failCount > 5)
                {
                    // Abandon data block
                    throw;
                }
                    
                failCount++;
            }

            // Remove the packet before returning it, otherwise it could be decoded twice
            incomingData.RemoveRange(0, Math.Min(msgSize, incomingData.Count));

            if (decoded != null)
                yield return decoded;

        } while (!ByteArrayUtils.IsBufferZeroedOut(incomingData));
    }

    public override string ToString()
    {
        return $"SppMessage[MessageID={Id}, PayloadSize={Size}, Type={(IsFragment ? "Fragment/" : string.Empty) + Type}, " +
               $"CRC16={Crc16}, Payload={{{BitConverter.ToString(Payload).Replace("-", " ")}}}]";
    }
}
