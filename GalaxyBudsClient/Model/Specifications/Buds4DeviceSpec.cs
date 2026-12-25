using System;
using System.Collections.Generic;
using GalaxyBudsClient.Message;
using GalaxyBudsClient.Model.Constants;
using GalaxyBudsClient.Model.Specifications.Touch;

namespace GalaxyBudsClient.Model.Specifications;

public class Buds4DeviceSpec : IDeviceSpec
{
    public Dictionary<Features, FeatureRule?> Rules => new()
    {
        { Features.SeamlessConnection, null },
        { Features.StereoPan, null},
        // 9-band custom EQ: Buds3-generation feature (research-confirmed via Galaxy Wearable)
        { Features.CustomEqualizer, null },
        { Features.FirmwareUpdates, null },
        { Features.NoiseControl, null },
        { Features.NoiseControlAdaptive, null },
        { Features.AdaptiveVolume, null },
        { Features.SirenDetect, null },
        { Features.AutoPauseResume, null },
        { Features.AdaptiveEq, null },
        // R540 supports master volume but only acknowledges SET_CUSTOM_AMBIENT.
        { Features.AmbientSound, null },
        { Features.Anc, null },
        { Features.GamingMode, null },
        { Features.CaseBattery, null },
        { Features.FragmentedMessages, null },
        { Features.BixbyWakeup, null },
        { Features.GearFitTest, null },
        { Features.AdvancedTouchLock, null },
        { Features.AdvancedTouchLockForCalls, null },
        { Features.AdvancedTouchLockSwipe, null },
        { Features.NoiseControlsWithOneEarbud, null },
        { Features.AmbientSidetone, null },
        { Features.FmgRingWhileWearing, null },
        { Features.DebugSku, null },
        { Features.CallPathControl, null },
        { Features.ChargingState, null },
        { Features.NoiseControlModeDualSide, null },
        { Features.PairingMode, null },
        { Features.AmbientSoundVolume, null },
        { Features.DeviceColor, null },
        { Features.Rename, null },
        { Features.SpatialSensor, null  },
        { Features.SmartThingsFind, null },
        { Features.UsageReport, null },
        { Features.AdjustSoundSync, null },
        { Features.HotCommandLanguageUpdate, new FeatureRule(2) },
        { Features.SelfDiagnosis, null },
        { Features.WirelessCharging, null }
    };

    public Models Device => Models.Buds4;
    public string DeviceBaseName => "Buds4";
    public ITouchMap TouchMap => new StandardTouchMap();
    public Guid ServiceUuid => Uuids.SppNew;

    public IEnumerable<TrayItemTypes> TrayShortcuts => Array.AsReadOnly(
        [
            TrayItemTypes.ToggleNoiseControl,
            TrayItemTypes.ToggleEqualizer
        ]
    );
        
    public string IconResourceKey => "Pro";
    public int MaximumAmbientVolume => 2;
    public byte StartOfMessage => (byte)MsgConstants.Som;
    public byte EndOfMessage => (byte)MsgConstants.Eom;
}
