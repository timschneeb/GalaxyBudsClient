using System;
using System.Collections.Generic;
using GalaxyBudsClient.Message;
using GalaxyBudsClient.Model.Constants;
using GalaxyBudsClient.Model.Specifications.Touch;

namespace GalaxyBudsClient.Model.Specifications;

public class Buds4ProDeviceSpec : IDeviceSpec
{
    public Dictionary<Features, FeatureRule?> Rules => new()
    {
        { Features.SeamlessConnection, null },
        { Features.StereoPan, null },
        // DoubleTapVolume ("double-tap earbud edge") confirmed unsupported on Buds4 Pro (2026-06-21)
        { Features.FirmwareUpdates, null },
        { Features.DetectConversations, null },
        { Features.NoiseControl, null },
        { Features.NoiseControlAdaptive, null },
        { Features.AdaptiveVolume, null },
        { Features.SirenDetect, null },
        { Features.AutoPauseResume, null },
        { Features.AdaptiveEq, null },
        { Features.NoiseControlModeDualSide, null },
        { Features.GamingMode, null },
        { Features.CaseBattery, null },
        { Features.FragmentedMessages, null },
        { Features.SpatialSensor, null },
        { Features.BixbyWakeup, null },
        { Features.GearFitTest, null },
        { Features.AmbientSound, null },
        { Features.AmbientSoundVolume, null },
        { Features.CustomEqualizer, null },
        { Features.Anc, null },
        { Features.AncLevelSlider, null },
        { Features.AmbientSidetone, null },
        { Features.AmbientCustomize, null },
        { Features.AmbientVoiceBoost, null },
        { Features.NoiseControlsWithOneEarbud, null },
        { Features.DebugSku, null },
        { Features.AdvancedTouchLock, null },
        { Features.AdvancedTouchLockForCalls, null },
        { Features.AdvancedTouchLockSwipe, null },
        { Features.FmgRingWhileWearing, null },
        { Features.CallPathControl, null },
        { Features.ChargingState, null },
        { Features.AutoAdjustSound, null },
        { Features.HeadTracking, null },
        { Features.CradleSerialNumber, null },
        { Features.DeviceColor, null },
        { Features.Rename, null },
        { Features.SmartThingsFind, null },
        { Features.UsageReport, null },
        { Features.AdjustSoundSync, null },
        { Features.LoudSoundReduction, null },
        { Features.VoiceCommands, null },
        { Features.HotCommandLanguageUpdate, new FeatureRule(2) },
        { Features.SelfDiagnosis, null },
        { Features.WirelessCharging, null }
    };
        
    public Models Device => Models.Buds4Pro;
    public string DeviceBaseName => "Buds4 Pro";
    public ITouchMap TouchMap => new StandardTouchMap();
    public Guid ServiceUuid => Uuids.SppNew;
    
    public IEnumerable<TrayItemTypes> TrayShortcuts => Array.AsReadOnly(
        [
            TrayItemTypes.ToggleNoiseControl,
            TrayItemTypes.ToggleEqualizer
        ]
    );
        
    public string IconResourceKey => "Pro";
    public int MaximumAmbientVolume => 4;
    public byte StartOfMessage => (byte)MsgConstants.Som;
    public byte EndOfMessage => (byte)MsgConstants.Eom;
}
