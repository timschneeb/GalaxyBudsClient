using System;
using System.Collections.Generic;
using GalaxyBudsClient.Message;
using GalaxyBudsClient.Model.Constants;
using GalaxyBudsClient.Model.Specifications.Touch;

namespace GalaxyBudsClient.Model.Specifications;

public class BudsOnDeviceSpec : IDeviceSpec
{
    public Dictionary<Features, FeatureRule?> Rules => new()
    {
        { Features.CaseBattery, null },
        { Features.ChargingState, null },
        { Features.FragmentedMessages, null },
        { Features.StereoPan, null },
        { Features.CustomEqualizer, null },
        { Features.AdvancedTouchLock, null },
        { Features.AdvancedTouchLockForCalls, null },
        { Features.TouchHoldVolume, null },
        { Features.AutoPauseResume, null },
        { Features.AutomaticEarDetection, null },
        { Features.CallPathControl, null },
        { Features.SeamlessConnection, null },
        { Features.VoiceCommands, null },
        { Features.HotCommandLanguageUpdate, null },
        { Features.FmgRingWhileWearing, null },
        { Features.DebugSku, null },
        { Features.AdjustSoundSync, null },
        { Features.SelfDiagnosis, null }
    };

    public Models Device => Models.BudsOn;
    public string DeviceBaseName => "Buds On";
    public ITouchMap TouchMap => new BudsOnTouchMap();
    public Guid ServiceUuid => Uuids.SppNew;
    public IEnumerable<TrayItemTypes> TrayShortcuts => [TrayItemTypes.ToggleEqualizer];
    public string IconResourceKey => "Pro";
    public int MaximumAmbientVolume => 0;
    public byte StartOfMessage => (byte)MsgConstants.Som;
    public byte EndOfMessage => (byte)MsgConstants.Eom;
}
