using System;
using System.IO;
using GalaxyBudsClient.Generated.Model.Attributes;
using GalaxyBudsClient.Model.Attributes;
using GalaxyBudsClient.Model.Constants;
using GalaxyBudsClient.Model.Specifications;
using GalaxyBudsClient.Utils;
using Org.BouncyCastle.Asn1.X509;
using Serilog;

namespace GalaxyBudsClient.Message.Decoder;

[MessageDecoder(MsgIds.EXTENDED_STATUS_UPDATED)]
public class ExtendedStatusUpdateDecoder : BaseMessageDecoder, IBasicStatusUpdate
{
    public int Revision { init; get; }
    public int EarType { init; get; }
    public int BatteryL { init; get; }
    public int BatteryR { init; get; }
    public bool IsCoupled { init; get; }
    public DevicesInverted MainConnection { init; get; }
    public LegacyWearStates WearState { init; get; }
    public int EqualizerMode { init; get; }
    public bool TouchpadLock { init; get; }
    public TouchOptions TouchpadOptionL { init; get; }
    public TouchOptions TouchpadOptionR { init; get; }
    public bool SeamlessConnectionEnabled { init; get; }
    
    [Device(Models.Buds, Models.BudsPlus)]
    public bool AmbientSoundEnabled { init; get; }
    [Device(Models.BudsLive, Selector.NotEqual)]
    public int AmbientSoundVolume { init; get; }


    [Device(Models.Buds)]
    public AmbientTypes AmbientSoundMode { init; get; }
    [Device(Models.Buds)]
    public bool EqualizerEnabled { init; get; }


    [Device(Models.BudsPlus, Selector.GreaterEqual)]
    public PlacementStates PlacementL { init; get; }
    [Device(Models.BudsPlus, Selector.GreaterEqual)]
    public PlacementStates PlacementR { init; get; }
    [Device(Models.BudsPlus, Selector.GreaterEqual)]
    public int BatteryCase { init; get; }
    [Device(Models.BudsPlus, Selector.GreaterEqual)]
    public bool OutsideDoubleTap { init; get; }

    [Device(Models.BudsPlus, Selector.GreaterEqual)]
    public DeviceIds ColorL { init; get; }
    [Device(Models.BudsPlus, Selector.GreaterEqual)]
    public DeviceIds ColorR { init; get; }
    [Device(Models.BudsPlus, Selector.GreaterEqual)]
    public DeviceIds DeviceColor => IsCoupled ? ColorR != 0 ? ColorR : ColorL : 
        MainConnection == DevicesInverted.R ? ColorR : ColorL;
    
    [Device(Models.BudsPlus, Selector.GreaterEqual)]
    public bool AdjustSoundSync { init; get; }
    [Device(Models.BudsPlus, Selector.GreaterEqual)]
    public bool SideToneEnabled { init; get; }
    [Device(Models.BudsPlus, Selector.GreaterEqual)]
    public bool ExtraHighAmbientEnabled { init; get; }


    [Device(Models.BudsLive)]
    public bool RelieveAmbient { init; get; }
    [Device(Models.BudsLive, Selector.GreaterEqual)]
    public bool VoiceWakeUp { init; get; }
    [Device(Models.BudsLive, Selector.GreaterEqual)]
    public int VoiceWakeUpLang { init; get; }
    [Device(Models.BudsPlus, Selector.GreaterEqual)]
    public int FmmRevision { init; get; }
    [Device(Models.BudsLive)]
    public bool NoiseCancelling { init; get; }


    [Device(Models.BudsPro, Selector.GreaterEqual)]
    public NoiseControlModes NoiseControlMode { init; get; }
    [Device(Models.BudsPro, Selector.GreaterEqual)]
    public bool NoiseControlTouchOff { init; get; }
    [Device(Models.BudsPro, Selector.GreaterEqual)]
    public bool NoiseControlTouchAnc { init; get; }
    [Device(Models.BudsPro, Selector.GreaterEqual)]
    public bool NoiseControlTouchAmbient { init; get; }
    [Device(Models.Buds3, Selector.GreaterEqual)]
    public bool NoiseControlTouchAdaptive { init; get; }

        
    [Device(Models.BudsPro, Selector.GreaterEqual)]
    public bool NoiseControlTouchLeftOff { init; get; }
    [Device(Models.BudsPro, Selector.GreaterEqual)]
    public bool NoiseControlTouchLeftAnc { init; get; }
    [Device(Models.BudsPro, Selector.GreaterEqual)]
    public bool NoiseControlTouchLeftAmbient { init; get; }
    [Device(Models.Buds3, Selector.GreaterEqual)]
    public bool NoiseControlTouchLeftAdaptive { init; get; }
        
        
    [Device(Models.BudsPro, Selector.GreaterEqual)]
    public bool SpeakSeamlessly { init; get; }

    [Device(Models.BudsPro, Selector.GreaterEqual)]
    public byte NoiseReductionLevel { init; get; }
    [Device(Models.BudsPro, Selector.GreaterEqual)]
    public bool AutoSwitchAudioOutput { init; get; }

    [Device(Models.BudsPro, Models.Buds2Pro)]
    public bool DetectConversations { init; get; } = true;
    [Device(Models.BudsPro, Models.Buds2Pro)]
    public byte DetectConversationsDuration { init; get; }
    [Device(Models.BudsLive, Selector.GreaterEqual)]
    public bool SpatialAudio { init; get; }
        
    [Device(Models.BudsLive, Selector.GreaterEqual)]
    public byte HearingEnhancements { init; get; }
        
    [Device(Models.Buds2, Selector.GreaterEqual)]
    public bool SingleTapOn { init; get; }
    [Device(Models.Buds2, Selector.GreaterEqual)]
    public bool DoubleTapOn { init; get; }
    [Device(Models.Buds2, Selector.GreaterEqual)]
    public bool TripleTapOn { init; get; }
    [Device(Models.Buds2, Selector.GreaterEqual)]
    public bool TouchHoldOn { init; get; }
    [Device(Models.Buds2, Selector.GreaterEqual)]
    public bool DoubleTapForCallOn { init; get; }
    [Device(Models.Buds2, Selector.GreaterEqual)]
    public bool TouchHoldOnForCallOn { init; get; }
    [Device(Models.Buds3, Selector.GreaterEqual)]
    public bool SwipeOn { init; get; }

    [Device(Models.Buds2, Selector.GreaterEqual)]
    public byte TouchType { init; get; }
    [Device(Models.BudsPro, Selector.GreaterEqual)]
    public bool NoiseControlsWithOneEarbud { init; get; }
        
    [Device(Models.BudsPro, Selector.GreaterEqual)]
    public bool AmbientCustomVolumeOn { init; get; }
    [Device(Models.BudsPro, Selector.GreaterEqual)]
    public byte AmbientCustomVolumeLeft { init; get; }
    [Device(Models.BudsPro, Selector.GreaterEqual)]
    public byte AmbientCustomVolumeRight { init; get; }
    [Device(Models.BudsPro, Selector.GreaterEqual)]
    public byte AmbientCustomSoundTone { init; get; }
    [Device(Models.BudsPlus, Selector.GreaterEqual)]
    public bool CallPathControl { init; get; } 
    
    [Device(Models.Buds2, Selector.GreaterEqual)]
    public bool IsLeftCharging { init; get; }

    [Device(Models.Buds2, Selector.GreaterEqual)]
    public bool IsRightCharging { init; get; } 
    [Device(Models.Buds2, Selector.GreaterEqual)]
    public bool IsCaseCharging { init; get; }

    [Device(Models.Buds2Pro, Selector.GreaterEqual)]
    public byte HearingTestValue { init; get; }
    [Device(Models.Buds2Pro, Selector.GreaterEqual)]
    public byte BixbyKeyword { init; get; }
    [Device(Models.Buds2Pro, Selector.GreaterEqual)]
    public bool NeckStretchCalibration { init; get; }
    [Device(Models.Buds2Pro, Selector.GreaterEqual)]
    public byte CustomizeNoiseReductionLevel { init; get; }
    [Device(Models.Buds2Pro, Selector.GreaterEqual)]
    public bool CustomizeConversationBoost { init; get; }
    [Device(Models.Buds4Pro)]
    public byte AmbientBeamforming { init; get; }
    [Device(Models.Buds2Pro)]
    public bool ExtraClearCallSound { init; get; }
    [Device(Models.Buds2Pro, Selector.GreaterEqual)]
    public bool SpatialAudioHeadTracking { init; get; }
    [Device(Models.Buds2Pro, Selector.GreaterEqual)]
    public bool AutoAdjustSound { init; get; }
    [Device(Models.Buds3, Selector.GreaterEqual)]
    public bool AutoPauseResume { init; get; }
    [Device(Models.Buds3, Selector.GreaterEqual)]
    public bool HotCommandEnabled { get; init; }
    [Device(Models.Buds3, Selector.GreaterEqual)]
    public byte HotCommandLanguage { get; init; }
    [Device(Models.Buds3, Selector.GreaterEqual)]
    public string? HotCommandVersion { get; init; }
    [Device(Models.Buds3, Selector.GreaterEqual)]
    public byte PeqMod { get; init; }
    [Device(Models.Buds3, Selector.GreaterEqual)]
    public bool AdaptiveVolumeEnabled { get; init; }
    [Device(Models.Buds3, Selector.GreaterEqual)]
    public bool AdaptSoundEnabled { get; init; }
    [Device(Models.Buds3Pro, Selector.GreaterEqual)]
    public byte LightingControl { get; init; }
    public BudsLightingStyle? LightingStyle => LightingControl switch
    {
        (byte)BudsLightingStyle.Steady => BudsLightingStyle.Steady,
        (byte)BudsLightingStyle.Blinking => BudsLightingStyle.Blinking,
        (byte)BudsLightingStyle.Fade => BudsLightingStyle.Fade,
        _ => null
    };
    [Device(Models.Buds3Pro, Selector.GreaterEqual)]
    public byte DoublePinchAndHoldAdvanced { get; init; }
    [Device(Models.Buds3Pro, Selector.GreaterEqual)]
    public bool SirenDetect { get; init; }
    [Device(Models.Buds4, Selector.GreaterEqual)]
    public bool AdaptiveEqEnabled { get; init; }
    [Device(Models.Buds4, Selector.GreaterEqual)]
    public byte QuickLaunchAdvanced { get; init; }
    [Device(Models.Buds4Pro)]
    public bool LoudSoundReductionEnabled { get; init; }
    [Device(Models.Buds4Pro)]
    public byte? AdaptiveResponseLevel { get; init; }
    [Device(Models.BudsOn)]
    public byte? GestureEnable { get; init; }
    [Device(Models.BudsOn)]
    public byte? GestureMode { get; init; }
    [Device(Models.BudsOn)]
    public bool? AutomaticEarDetection { get; init; }

    /// <remarks>
    /// Important: The parameterless constructor must only be used for unit tests
    /// </remarks>
    public ExtendedStatusUpdateDecoder() : base(new SppMessage()) {}
    
    public ExtendedStatusUpdateDecoder(SppMessage msg) : base(msg)
    {
        // TODO: clean this up
        
        Revision = msg.Payload[0];
        EarType = msg.Payload[1];
        BatteryL = msg.Payload[2];
        BatteryR = msg.Payload[3];
        IsCoupled = Convert.ToBoolean(msg.Payload[4]);
        MainConnection = (DevicesInverted)msg.Payload[5];
        
        if (TargetModel == Models.Buds)
        {
            WearState = (LegacyWearStates)msg.Payload[6];
            AmbientSoundEnabled = Convert.ToBoolean(msg.Payload[7]);
            AmbientSoundMode = (AmbientTypes)msg.Payload[8];
            AmbientSoundVolume = msg.Payload[9];
            EqualizerEnabled = Convert.ToBoolean(msg.Payload[10]);
            EqualizerMode = msg.Payload[11];

            if (msg.Size > 13)
            {
                TouchpadLock = Convert.ToBoolean(msg.Payload[12]);
                TouchpadOptionL = DeviceSpec.TouchMap.FromByte((byte)((msg.Payload[13] & 0xF0) >> 4));
                TouchpadOptionR = DeviceSpec.TouchMap.FromByte((byte)(msg.Payload[13] & 0x0F));
                if (Revision >= 3)
                {
                    SeamlessConnectionEnabled = msg.Payload[14] == 0;
                }
            }
            else
            {
                TouchpadLock = Convert.ToBoolean((msg.Payload[12] & 0xF0) >> 4);
                TouchpadOptionL = DeviceSpec.TouchMap.FromByte((byte)(msg.Payload[12] & 0x0F));
                TouchpadOptionR = DeviceSpec.TouchMap.FromByte((byte)(msg.Payload[12] & 0x0F));
                if (Revision >= 3)
                {
                    SeamlessConnectionEnabled = msg.Payload[13] == 0;
                }
            }
               
            // Emulate PlacementL and PlacementR
            switch (WearState)
            {
                case LegacyWearStates.Both:
                    PlacementL = PlacementStates.Wearing;
                    PlacementR = PlacementStates.Wearing;
                    break;
                case LegacyWearStates.L:
                    PlacementL = PlacementStates.Wearing;
                    PlacementR = PlacementStates.Idle;
                    break;
                case LegacyWearStates.R:
                    PlacementL = PlacementStates.Idle;
                    PlacementR = PlacementStates.Wearing;
                    break;
                default:
                    PlacementL = PlacementStates.Idle;
                    PlacementR = PlacementStates.Idle;
                    break;
            }
        }
        else // >= Buds+
        {
            PlacementL = (PlacementStates)((msg.Payload[6] & 240) >> 4);
            PlacementR = (PlacementStates)(msg.Payload[6] & 15);
            
            // Emulate the legacy WearState property
            if (PlacementL == PlacementStates.Wearing && PlacementR == PlacementStates.Wearing)
                WearState = LegacyWearStates.Both;
            else if (PlacementL == PlacementStates.Wearing)
                WearState = LegacyWearStates.L;
            else if (PlacementR == PlacementStates.Wearing)
                WearState = LegacyWearStates.R;
            else
                WearState = LegacyWearStates.None;

            BatteryCase = msg.Payload[7];

            if (TargetModel == Models.BudsPlus)
            {
                AmbientSoundEnabled = Convert.ToBoolean(msg.Payload[8]);
                AmbientSoundVolume = msg.Payload[9];

                AdjustSoundSync = msg.Payload[10] == 1;
                EqualizerMode = msg.Payload[11];
                TouchpadLock = Convert.ToBoolean(msg.Payload[12]);

                TouchpadOptionL = DeviceSpec.TouchMap.FromByte((byte)((msg.Payload[13] & 240) >> 4));
                TouchpadOptionR = DeviceSpec.TouchMap.FromByte((byte)(msg.Payload[13] & 15));

                OutsideDoubleTap = msg.Payload[14] == 1;

                var colorL = BitConverter.ToInt16(msg.Payload, 15);
                ColorL = DeviceIdsExtensions.IsDefined((DeviceIds)colorL) ? (DeviceIds)colorL : DeviceIds.Unknown;
                var colorR = BitConverter.ToInt16(msg.Payload, 17);
                ColorR = DeviceIdsExtensions.IsDefined((DeviceIds)colorR) ? (DeviceIds)colorR : DeviceIds.Unknown;
                
                if (Revision >= 8)
                {
                    SideToneEnabled = msg.Payload[19] == 1;
                }

                if (Revision >= 9)
                {
                    ExtraHighAmbientEnabled = msg.Payload[20] == 1;
                }

                if (Revision >= 11)
                {
                    SeamlessConnectionEnabled = msg.Payload[21] == 0;
                }
                
                if (Revision >= 12)
                {
                    FmmRevision = msg.Payload[22];
                }
                
                if (Revision >= 13)
                {
                    CallPathControl = msg.Payload[23] == 0;
                }
            }
            else // >= Buds Live
            {
                AdjustSoundSync = msg.Payload[8] == 1;
                EqualizerMode = msg.Payload[9];
                TouchpadLock = Convert.ToBoolean(msg.Payload[10]);

                if (!DeviceSpec.Supports(Features.AdvancedTouchLock)) // <= Buds Pro
                {
                    TouchpadLock = msg.Payload[10] == 1;
                }
                else // >= Buds2
                {
                    if (TargetModel is Models.Buds4 or Models.Buds4Pro)
                    {
                        // Buds4 layout, verified against the official Galaxy
                        // Buds app: bit3 single tap, bit2 double tap, bit1
                        // triple tap, bit0 pinch and hold, bit4/5 gestures
                        // during calls, bit6 volume swipe, bit7 master switch.
                        // There is no touchpad lock flag.
                        TouchpadLock = false;
                        SingleTapOn = (msg.Payload[10] & (1 << 3)) != 0;
                        DoubleTapOn = (msg.Payload[10] & (1 << 2)) != 0;
                        TripleTapOn = (msg.Payload[10] & (1 << 1)) != 0;
                        TouchHoldOn = (msg.Payload[10] & (1 << 0)) != 0;
                        SwipeOn = (msg.Payload[10] & (1 << 6)) != 0;

                        if (DeviceSpec.Supports(Features.AdvancedTouchLockForCalls))
                        {
                            DoubleTapForCallOn = (msg.Payload[10] & (1 << 4)) != 0;
                            TouchHoldOnForCallOn = (msg.Payload[10] & (1 << 5)) != 0;
                        }
                    }
                    else
                    {
                        TouchHoldOn = (msg.Payload[10] & (1 << 0)) == 1;
                        TripleTapOn = (msg.Payload[10] & (1 << 1)) == 2;
                        DoubleTapOn = (msg.Payload[10] & (1 << 2)) == 4;
                        SingleTapOn = (msg.Payload[10] & (1 << 3)) == 8;
                        TouchpadLock = (msg.Payload[10] & (1 << 7)) != 128;

                        if (DeviceSpec.Supports(Features.AdvancedTouchLockForCalls))
                        {
                            TouchHoldOnForCallOn = (msg.Payload[10] & (1 << 5)) == 32;
                            DoubleTapForCallOn = (msg.Payload[10] & (1 << 4)) == 16;
                        }

                        if (DeviceSpec.Supports(Features.AdvancedTouchLockSwipe) ||
                            DeviceSpec.Supports(Features.BudsLighting))
                        {
                            SwipeOn = (msg.Payload[10] & (1 << 6)) == 64;
                        }
                    }
                }

                TouchpadOptionL = DeviceSpec.TouchMap.FromByte((byte)((msg.Payload[11] & 240) >> 4));
                TouchpadOptionR = DeviceSpec.TouchMap.FromByte((byte)(msg.Payload[11] & 15));

                if (TargetModel == Models.BudsLive)
                {
                    NoiseCancelling = msg.Payload[12] == 1;
                }
                else
                {
                    NoiseControlMode = (NoiseControlModes)msg.Payload[12];
                }

                VoiceWakeUp = msg.Payload[13] == 1;

                var colorL = BitConverter.ToInt16(msg.Payload, 14);
                ColorL = DeviceIdsExtensions.IsDefined((DeviceIds)colorL) ? (DeviceIds)colorL : DeviceIds.Unknown;
                var colorR = BitConverter.ToInt16(msg.Payload, 16);
                ColorR = DeviceIdsExtensions.IsDefined((DeviceIds)colorR) ? (DeviceIds)colorR : DeviceIds.Unknown;

                VoiceWakeUpLang = msg.Payload[18];

                if (DeviceSpec.Supports(Features.SeamlessConnection)) // >= Buds Live
                {
                    SeamlessConnectionEnabled = msg.Payload[19] == 0;
                }

                if (DeviceSpec.Supports(Features.SmartThingsFind)) // >= Buds Live
                {
                    FmmRevision = msg.Payload[20];
                }

                if (TargetModel == Models.BudsOn)
                {
                    // U600XXU0AZK4, revision 1. Bytes 60-62 are unrelated to the R640 noise monitor.
                    HearingEnhancements = msg.Payload[25];
                    CallPathControl = msg.Payload[34] == 0;
                    var chargingStatus = msg.Payload[43];
                    IsLeftCharging = (chargingStatus & 0x10) != 0;
                    IsRightCharging = (chargingStatus & 0x04) != 0;
                    IsCaseCharging = (chargingStatus & 0x01) != 0;
                    AutoPauseResume = msg.Payload[46] == 1;
                    HotCommandEnabled = msg.Payload[47] == 1;
                    HotCommandLanguage = msg.Payload[48];
                    QuickLaunchAdvanced = msg.Payload[51];
                    HotCommandVersion = $"{msg.Payload[54]}.{msg.Payload[55]}.{msg.Payload[56]}";
                    if (msg.Payload.Length >= 63)
                    {
                        GestureEnable = msg.Payload[60];
                        GestureMode = msg.Payload[61];
                        if (msg.Payload[62] <= 1)
                            AutomaticEarDetection = msg.Payload[62] == 1;
                    }
                }
                else if (TargetModel == Models.BudsLive)
                {
                    if (Revision >= 5)
                    {
                        RelieveAmbient = msg.Payload[21] == 1;
                    }

                    if (Revision >= 7)
                    {
                        HearingEnhancements = msg.Payload[22];
                    }

                    if (Revision >= 8)
                    {
                        CallPathControl = msg.Payload[23] == 0;
                    }

                    if (Revision >= 9)
                    {
                        SpatialAudio = msg.Payload[24] == 1;
                    }
                }
                else // >= BudsPro
                {
                    if (TargetModel >= Models.Buds3)
                    {
                        NoiseControlTouchAmbient = ByteArrayUtils.ValueOfBinaryDigit(msg.Payload[21], 0) == 1;
                        NoiseControlTouchAdaptive = ByteArrayUtils.ValueOfBinaryDigit(msg.Payload[21], 1) == 2;
                        NoiseControlTouchOff = ByteArrayUtils.ValueOfBinaryDigit(msg.Payload[21], 2) == 4;
                        NoiseControlTouchAnc = ByteArrayUtils.ValueOfBinaryDigit(msg.Payload[21], 3) == 8;
                        NoiseControlTouchLeftAmbient = ByteArrayUtils.ValueOfBinaryDigit(msg.Payload[21], 4) == 16;
                        NoiseControlTouchLeftAdaptive = ByteArrayUtils.ValueOfBinaryDigit(msg.Payload[21], 5) == 32;
                        NoiseControlTouchLeftOff = ByteArrayUtils.ValueOfBinaryDigit(msg.Payload[21], 6) == 64;
                        NoiseControlTouchLeftAnc = ByteArrayUtils.ValueOfBinaryDigit(msg.Payload[21], 7) == 128;
                    }
                    else
                    {
                        NoiseControlTouchOff = ByteArrayUtils.ValueOfBinaryDigit(msg.Payload[21], 0) == 1;
                        NoiseControlTouchAmbient = ByteArrayUtils.ValueOfBinaryDigit(msg.Payload[21], 1) == 2;
                        NoiseControlTouchAnc = ByteArrayUtils.ValueOfBinaryDigit(msg.Payload[21], 2) == 4;

                        if (DeviceSpec.Supports(Features.NoiseControlModeDualSide)) // >= BudsPro
                        {
                            NoiseControlTouchLeftOff = ByteArrayUtils.ValueOfBinaryDigit(msg.Payload[21], 4) == 16;
                            NoiseControlTouchLeftAmbient = ByteArrayUtils.ValueOfBinaryDigit(msg.Payload[21], 5) == 32;
                            NoiseControlTouchLeftAnc = ByteArrayUtils.ValueOfBinaryDigit(msg.Payload[21], 6) == 64;
                        } 
                    }
                    
                    if (TargetModel == Models.BudsPro && Revision < 3)
                    {
                        ExtraHighAmbientEnabled = msg.Payload[22] == 1;
                    }
                    else
                    {
                        SpeakSeamlessly = msg.Payload[22] == 1;
                    }
                    
                    AmbientSoundVolume = msg.Payload[23];
                    NoiseReductionLevel = msg.Payload[24];
                    
                    if (TargetModel == Models.BudsPro)
                    {
                        AutoSwitchAudioOutput = msg.Payload[25] == 1;
                        
                        DetectConversations = msg.Payload[26] == 1;
                        DetectConversationsDuration = msg.Payload[27];
                        if (DetectConversationsDuration > 2)
                        {
                            DetectConversationsDuration = 1;
                        }
                        
                        if (Revision > 1)
                        {
                            SpatialAudio = msg.Payload[28] == 1;
                        }

                        if (Revision >= 5)
                        {
                            HearingEnhancements = msg.Payload[29];
                        }

                        if (Revision >= 6)
                        {
                            ExtraHighAmbientEnabled = msg.Payload[30] == 1;
                        }

                        if (Revision >= 7)
                        {
                            OutsideDoubleTap = msg.Payload[31] == 1;
                        }

                        if (Revision >= 8)
                        {
                            NoiseControlsWithOneEarbud = msg.Payload[32] == 1;
                            AmbientCustomVolumeOn = msg.Payload[33] == 1;
                            AmbientCustomVolumeLeft = ByteArrayUtils.ValueOfLeft(msg.Payload[34]);
                            AmbientCustomVolumeRight = ByteArrayUtils.ValueOfRight(msg.Payload[34]);
                            AmbientCustomSoundTone = msg.Payload[35];
                        }

                        if (Revision >= 9)
                        {
                            SideToneEnabled = msg.Payload[36] == 1;
                        }

                        if (Revision >= 10)
                        {
                            CallPathControl = msg.Payload[37] == 0;
                        }
                    }
                    else if (TargetModel == Models.Buds2)
                    {
                        HearingEnhancements = msg.Payload[25];
                        ExtraHighAmbientEnabled = msg.Payload[26] == 1;

                        if (Revision >= 2)
                        {
                            TouchType = msg.Payload[27];
                        }

                        if (Revision >= 3)
                        {
                            NoiseControlsWithOneEarbud = msg.Payload[28] == 1;
                        }

                        if (Revision >= 5)
                        {
                            AmbientCustomVolumeOn = msg.Payload[29] == 1;
                            AmbientCustomVolumeLeft = ByteArrayUtils.ValueOfLeft(msg.Payload[30]);
                            AmbientCustomVolumeRight = ByteArrayUtils.ValueOfRight(msg.Payload[30]);
                            AmbientCustomSoundTone = msg.Payload[31];
                            OutsideDoubleTap = msg.Payload[32] == 1;
                        }

                        if (Revision >= 6)
                        {
                            SideToneEnabled = msg.Payload[33] == 1;
                        }

                        if (Revision >= 7)
                        {
                            CallPathControl = msg.Payload[34] == 0;
                        }

                        if (Revision >= 8)
                        {
                            SpatialAudio = msg.Payload[35] == 1;
                        }

                        if (Revision >= 10)
                        {
                            var chargingStatus = msg.Payload[36];
                            IsLeftCharging = ByteArrayUtils.ValueOfBinaryDigit(chargingStatus, 4) == 16;
                            IsRightCharging = ByteArrayUtils.ValueOfBinaryDigit(chargingStatus, 2) == 4;
                            IsCaseCharging = ByteArrayUtils.ValueOfBinaryDigit(chargingStatus, 0) == 1;
                        }
                    }
                    else if (TargetModel == Models.Buds2Pro)
                    {
                        HearingEnhancements = msg.Payload[25];

                        DetectConversations = msg.Payload[26] == 1;
                        DetectConversationsDuration = msg.Payload[27];
                        if (DetectConversationsDuration > 2)
                        {
                            DetectConversationsDuration = 1;
                        }

                        NoiseControlsWithOneEarbud = msg.Payload[28] == 1;

                        AmbientCustomVolumeOn = msg.Payload[29] == 1;
                        AmbientCustomVolumeLeft = ByteArrayUtils.ValueOfLeft(msg.Payload[30]);
                        AmbientCustomVolumeRight = ByteArrayUtils.ValueOfRight(msg.Payload[30]);
                        AmbientCustomSoundTone = msg.Payload[31];
                        OutsideDoubleTap = msg.Payload[32] == 1;
                        SideToneEnabled = msg.Payload[33] == 1;

                        using var reader = new BinaryReader(new MemoryStream(msg.Payload, 34, msg.Payload.Length - 34));

                        if (Revision >= 1)
                        {
                            CallPathControl = reader.ReadByte() == 0;
                            SpatialAudio = reader.ReadBoolean();
                            CustomizeConversationBoost = reader.ReadBoolean();
                            CustomizeNoiseReductionLevel = reader.ReadByte();
                            NeckStretchCalibration = reader.ReadBoolean();
                            BixbyKeyword = reader.ReadByte();
                            HearingTestValue = reader.ReadByte();
                        }

                        if (Revision >= 3)
                        {
                            AutoAdjustSound = reader.ReadBoolean();
                        }
                        else
                        {
                            AutoAdjustSound = HearingTestValue is not (0 or 1);
                        }

                        if (Revision >= 8)
                            SpatialAudioHeadTracking = reader.ReadBoolean();

                        if (Revision >= 11)
                        {
                            var chargingStatus = reader.ReadByte();
                            IsLeftCharging = ByteArrayUtils.ValueOfBinaryDigit(chargingStatus, 4) == 16;
                            IsRightCharging = ByteArrayUtils.ValueOfBinaryDigit(chargingStatus, 2) == 4;
                            IsCaseCharging = ByteArrayUtils.ValueOfBinaryDigit(chargingStatus, 0) == 1;
                        }

                        if (Revision >= 13)
                        {
                            ExtraClearCallSound = reader.ReadBoolean();
                            if (reader.PeekChar() != -1) // Check for EOF
                                ExtraHighAmbientEnabled = reader.ReadBoolean();
                        }
                    }
                    else // >= BudsFE
                    {
                        HearingEnhancements = msg.Payload[25];

                        DetectConversations = msg.Payload[26] == 1;
                        DetectConversationsDuration = msg.Payload[27];
                        if (DetectConversationsDuration > 2)
                        {
                            DetectConversationsDuration = 1;
                        }

                        NoiseControlsWithOneEarbud = msg.Payload[28] == 1;

                        AmbientCustomVolumeOn = msg.Payload[29] == 1;
                        AmbientCustomVolumeLeft = ByteArrayUtils.ValueOfLeft(msg.Payload[30]);
                        AmbientCustomVolumeRight = ByteArrayUtils.ValueOfRight(msg.Payload[30]);
                        AmbientCustomSoundTone = msg.Payload[31];
                        OutsideDoubleTap = msg.Payload[32] == 1;
                        SideToneEnabled = msg.Payload[33] == 1;

                        using var reader = new BinaryReader(new MemoryStream(msg.Payload, 34, msg.Payload.Length - 34));

                        CallPathControl = reader.ReadByte() == 0;
                        SpatialAudio = reader.ReadBoolean();
                        if (TargetModel == Models.Buds4Pro)
                            AmbientBeamforming = reader.ReadByte(); // [36], echoed in 0x82 byte 3
                        else
                            CustomizeConversationBoost = reader.ReadBoolean();
                        CustomizeNoiseReductionLevel = reader.ReadByte();
                        NeckStretchCalibration = reader.ReadBoolean();
                        BixbyKeyword = reader.ReadByte();
                        HearingTestValue = reader.ReadByte(); // also called noiseReductionAmplify (Buds3Pro)
                        if (TargetModel == Models.Buds4Pro)
                            CustomizeConversationBoost = HearingTestValue == 1; // [40], 0x82 byte 4
                        AutoAdjustSound = HearingTestValue is not (0 or 1);

                        if (TargetModel is Models.BudsFe or Models.BudsCore)
                        {
                            // TODO: Buds Core is not properly implemented; use BudsFe as it is probably the most similar
                            
                            _ = reader.ReadByte(); // Unused amplifyAmbientSound value
                            SpatialAudioHeadTracking = reader.ReadBoolean();

                            var chargingStatus = reader.ReadByte();
                            IsLeftCharging = ByteArrayUtils.ValueOfBinaryDigit(chargingStatus, 4) == 16;
                            IsRightCharging = ByteArrayUtils.ValueOfBinaryDigit(chargingStatus, 2) == 4;
                            IsCaseCharging = ByteArrayUtils.ValueOfBinaryDigit(chargingStatus, 0) == 1;
                        }
                        else if (TargetModel is Models.Buds3Fe or Models.Buds4 or Models.Buds4Pro)
                        {
                            // Buds4 generation tail (verified against the official
                            // Galaxy Buds app, kk/yn message parsers).
                            try
                            {
                                AutoAdjustSound = reader.ReadBoolean(); // [41]

                                SpatialAudioHeadTracking = reader.ReadBoolean(); // [42]

                                var chargingStatus = reader.ReadByte(); // [43]
                                IsLeftCharging = ByteArrayUtils.ValueOfBinaryDigit(chargingStatus, 4) == 16;
                                IsRightCharging = ByteArrayUtils.ValueOfBinaryDigit(chargingStatus, 2) == 4;
                                IsCaseCharging = ByteArrayUtils.ValueOfBinaryDigit(chargingStatus, 0) == 1;

                                ExtraClearCallSound = reader.ReadBoolean(); // [44]
                                if (reader.PeekChar() != -1)
                                    ExtraHighAmbientEnabled = reader.ReadBoolean(); // [45]
                                if (reader.PeekChar() != -1)
                                    AutoPauseResume = reader.ReadBoolean(); // [46]

                                HotCommandEnabled = reader.ReadBoolean(); // [47]
                                HotCommandLanguage = reader.ReadByte(); // [48]
                                AdaptiveEqEnabled = reader.ReadByte() == 1; // [49]
                                AdaptiveVolumeEnabled = reader.ReadBoolean(); // [50]
                                QuickLaunchAdvanced = reader.ReadByte(); // [51]
                                SirenDetect = reader.ReadBoolean(); // [52]
                                // The firmware uses 0xFF for the reset state.
                                AdaptSoundEnabled = reader.ReadByte() == 1; // [53]
                            }
                            catch (EndOfStreamException ex)
                            {
                                Log.Warning(ex, "Buds4 ExtendedStatusUpdate is only partially supported");
                            }

                            if (DeviceSpec.Supports(Features.HotCommandLanguageUpdate))
                            {
                                try
                                {
                                    HotCommandVersion = $"{reader.ReadByte()}.{reader.ReadByte()}.{reader.ReadByte()}"; // [54-56]
                                }
                                catch (EndOfStreamException ex)
                                {
                                    Log.Warning(ex, "Failed to read version of hot command");
                                }
                            }

                            // R540 ends at [59]. R640 reports the two noise monitor values in
                            // reverse order to the request. Never synthesize a missing level.
                            if (TargetModel == Models.Buds4Pro && msg.Payload.Length >= 62)
                            {
                                LoudSoundReductionEnabled = msg.Payload[60] == 1;
                                AdaptiveResponseLevel = msg.Payload[61];
                            }
                        }
                        else // >= Buds3
                        {
                            AutoAdjustSound = reader.ReadBoolean(); // [41]
                            SpatialAudioHeadTracking = reader.ReadBoolean(); // [42]

                            var chargingStatus = reader.ReadByte(); // [43]
                            IsLeftCharging = ByteArrayUtils.ValueOfBinaryDigit(chargingStatus, 4) == 16;
                            IsRightCharging = ByteArrayUtils.ValueOfBinaryDigit(chargingStatus, 2) == 4;
                            IsCaseCharging = ByteArrayUtils.ValueOfBinaryDigit(chargingStatus, 0) == 1;

                            // Reported by Buds3/Buds3 Pro/Buds4/Buds4 Pro, but only exposed on Buds2 Pro.
                            // Consume it to keep the following fields aligned.
                            ExtraClearCallSound = reader.ReadBoolean(); // [44]
                            if(reader.PeekChar() != -1)
                                ExtraHighAmbientEnabled = reader.ReadBoolean();
                            if(reader.PeekChar() != -1)
                                AutoPauseResume = reader.ReadBoolean();
                            
                            try {
                                HotCommandEnabled = reader.ReadBoolean();
                                HotCommandLanguage = reader.ReadByte();
                                PeqMod = reader.ReadByte();
                                AdaptiveVolumeEnabled = reader.ReadBoolean();
                            } catch (EndOfStreamException ex) {
                                Log.Warning(ex, "Revision 1 is only partially supported");
                            }
           
                            if (TargetModel == Models.Buds3)
                            {
                                try
                                {
                                    QuickLaunchAdvanced = reader.ReadByte(); // [51]
                                }
                                catch (EndOfStreamException ex)
                                {
                                    Log.Warning(ex, "Revision 1 is only partially supported");
                                }

                                if (DeviceSpec.Supports(Features.HotCommandLanguageUpdate)) 
                                {
                                    try 
                                    {
                                        HotCommandVersion = $"{reader.ReadByte()}.{reader.ReadByte()}.{reader.ReadByte()}";
                                    }
                                    catch (EndOfStreamException ex) {
                                        Log.Warning(ex, "Failed to read version of hot command");
                                    }
                                }
                            }
                            else // >= Buds3 Pro
                            {
                                try
                                {
                                    LightingControl = reader.ReadByte(); // [51]
                                    DoublePinchAndHoldAdvanced = reader.ReadByte(); // [52]
                                    SirenDetect = reader.ReadBoolean(); // [53]
                                    AdaptSoundEnabled = reader.ReadBoolean(); // [54]
                                }
                                catch (EndOfStreamException ex)
                                {
                                    Log.Warning(ex, "Revision 1 is only partially supported");
                                }

                                if (DeviceSpec.Supports(Features.HotCommandLanguageUpdate))
                                {
                                    try 
                                    {
                                        HotCommandVersion = $"{reader.ReadByte()}.{reader.ReadByte()}.{reader.ReadByte()}";
                                    } catch (EndOfStreamException ex) {
                                        Log.Warning(ex, "Failed to read version of hot command");
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
        
 
        if (DeviceSpec.Supports(Features.ChargingState, Revision))
        {
            if(IsLeftCharging)
                PlacementL = PlacementStates.Charging;
            if(IsRightCharging)
                PlacementR = PlacementStates.Charging;
        }
    }
}
