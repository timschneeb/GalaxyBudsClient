using System;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.Serialization;
using GalaxyBudsClient.Generated.I18N;
using GalaxyBudsClient.Generated.Model.Attributes;
using GalaxyBudsClient.Model.Attributes;
using GalaxyBudsClient.Platform;

namespace GalaxyBudsClient.Model
{
    namespace Constants
    {
        public static class Uuids
        {
            public static readonly Guid SppLegacy = new("{00001102-0000-1000-8000-00805f9b34fd}");
            public static readonly Guid SppStandard = new("{00001101-0000-1000-8000-00805F9B34FB}");
            public static readonly Guid SppNew = new("{2e73a4ad-332d-41fc-90e2-16bef06523f2}");
            public static readonly Guid SmepSpp = new("{f8620674-a1ed-41ab-a8b9-de9ad655729d}"); // alt mode
            public static readonly Guid LeAudio = new("{0000184e-0000-1000-8000-00805f9b34fb}");
            public static readonly Guid Handsfree = new("{0000111e-0000-1000-8000-00805f9b34fb}");
        }
      
        [SuppressMessage("ReSharper", "InconsistentNaming")]
        [CompiledEnum]
        public enum BixbyLanguages
        {
            [Description("de-DE")]
            de = 0,
            [Description("en-GB")] 
            enGb = 1,
            [Description("en-US")]
            enUs = 2,
            [Description("es-ES")]
            es = 3,
            [Description("fr-FR")]
            fr = 4,
            [Description("it-IT")]
            it = 5,
            [Description("ko-KR")]
            kr = 6,
            [Description("pt-BR")]
            br = 7,
            [Description("zh-CN")]
            cn = 8,
            [Description("hu-HU")]
            hu = 9
        }
        
        [SuppressMessage("ReSharper", "InconsistentNaming")]
        [SuppressMessage("ReSharper", "UnusedMember.Global")]
        [CompiledEnum]
        public enum Locales
        {
            [Description("English")]
            en,            
			[Description("Farsi(Persian)")]
            fa,  
            [Description("German")]
            de,
            [Description("Spanish")]
            es,
            [Description("Portuguese Brazil")]
            br,
            [Description("Portuguese")]
            pt,
            [Description("Polish")]
            pl,            
            [Description("Italian")]
            it,
            [Description("Korean")]
            ko,
            [Description("Japanese")]
            ja,
            [Description("Russian")]
            ru,
            [Description("Ukrainian")]
            ua,
            [Description("Czech")]
            cz,
            [Description("Turkish")]
            tr,
            [Description("Chinese (Simplified)")]
            cn,
            [Description("Chinese (Traditional)")]
            tw,
            [Description("Indonesian")]
            in_,
            [Description("Vietnamese")]
            vn,
            [Description("Greek")]
            gr,
            [Description("Romanian")]
            ro,
            [Description("Hebrew")]
            il,
            [Description("French")]
            fr,
            [Description("Hungarian")]
            hu,
			[Description("Dutch")]
			nl,
            [Description("Swedish")]
            sv,
            [Description("Slovak")]
            sk,
            [IgnoreDataMember, Description("custom_language.xaml")]
            custom
        }
        
        public enum SpatialAudioControl
        {
            Attach = 0,
            Detach = 1,
            AttachSuccess = 2,
            DetachSuccess = 3,
            KeepAlive = 4,
            WearOnOff = 5,
            QuerySensorSupported = 6,
            SpatialBufOn = 7,
            SpatialBufOff = 8,
            QueryGyroBiasExistence = 9,
            ManualGyrocalStart = 10,
            ManualGyrocalCancel = 11,
            ManualGyrocalQueryReady = 12,
            ResetGyroInUseBias = 13,
            
            DebugResetBiasAll = 64,
            DebugResetBiasInUse = 65,
            DebugResetPrintTimestamp = 66
        }
        
        public enum SpatialAudioData
        {
            Unknown,
            BudGrv = 32,
            WearOn = 33,
            WearOff = 34,
            BudGyrocal = 35,
            BudSensorStuck = 36,
            SensorSupported = 37,
            GyroBiasExistence = 38,
            ManualGyrocalReady = 39,
            ManualGyrocalNotReady = 40,
            BudGyrocalFail = 41
        }
        
        [CompiledEnum]
        public enum TemperatureUnits
        {
            [Description("F")]
            Fahrenheit,
            [Description("C")]
            Celsius
        }
        
        [CompiledEnum]
        public enum Themes
        {    
            [LocalizableDescription(Keys.DarkmodeDisabled)]
            Light,
            [LocalizableDescription(Keys.DarkmodeEnabled)]
            Dark,
            [LocalizableDescription(Keys.DarkmodeBlurEnabled)]
            DarkBlur,
            [RequiresPlatform(PlatformUtils.Platforms.Windows, 22000 /* Windows 11 */)]
            [LocalizableDescription(Keys.DarkmodeMicaEnabled)]
            DarkMica,
            
            [IgnoreDataMember, LocalizableDescription(Keys.DarkmodeSystem)]
            System // <- Disabled
        }

        [CompiledEnum]
        public enum PopupPlacement
        {
            [LocalizableDescription(Keys.ConnpopupPlacementTl)]
            TopLeft,
            [LocalizableDescription(Keys.ConnpopupPlacementTc)]
            TopCenter,
            [LocalizableDescription(Keys.ConnpopupPlacementTr)]
            TopRight,
            [LocalizableDescription(Keys.ConnpopupPlacementBl)]
            BottomLeft,
            [LocalizableDescription(Keys.ConnpopupPlacementBc)]
            BottomCenter,
            [LocalizableDescription(Keys.ConnpopupPlacementBr)]
            BottomRight
        }
        
        [CompiledEnum]
        public enum VoiceDetectTimeouts
        {    
            [LocalizableDescription(Keys.NcVoicedetectTimeoutItem)]
            Sec5 = 5,
            [LocalizableDescription(Keys.NcVoicedetectTimeoutItem)]
            Sec10 = 10,
            [LocalizableDescription(Keys.NcVoicedetectTimeoutItem)]
            Sec15 = 15
        }
        
        [CompiledEnum, SuppressMessage("ReSharper", "InconsistentNaming")]
        public enum Models
        {
            [ModelMetadata(Name = "", FwPattern = "", BuildPrefix = "")]
            NULL = 0,
            [ModelMetadata(Name = "Galaxy Buds", FwPattern = "R170", BuildPrefix = "R170")]
            Buds = 1,
            [ModelMetadata(Name = "Galaxy Buds+", FwPattern = "SM-R175", BuildPrefix = "R175")]
            BudsPlus = 2,
            [ModelMetadata(Name = "Galaxy Buds Live", FwPattern = "SM-R180", BuildPrefix = "R180")]
            BudsLive = 3,
            [ModelMetadata(Name = "Galaxy Buds Pro", FwPattern = "SM-R190", BuildPrefix = "R190")]
            BudsPro = 4,
            [ModelMetadata(Name = "Galaxy Buds2", FwPattern = "SM-R177", BuildPrefix = "R177")]
            Buds2 = 5,
            [ModelMetadata(Name = "Galaxy Buds2 Pro", FwPattern = "SM-R510", BuildPrefix = "R510")]
            Buds2Pro = 6,
            [ModelMetadata(Name = "Galaxy Buds FE", FwPattern = "SM-R400N", BuildPrefix = "R400N")]
            BudsFe = 7,
            [ModelMetadata(Name = "Galaxy Buds Core", FwPattern = "SM-R410", BuildPrefix = "R410")]
            BudsCore = 8,
            [ModelMetadata(Name = "Galaxy Buds3", FwPattern = "SM-R530", BuildPrefix = "R530")]
            Buds3 = 9,
            [ModelMetadata(Name = "Galaxy Buds3 Pro", FwPattern = "SM-R630", BuildPrefix = "R630")]
            Buds3Pro = 10,
            [ModelMetadata(Name = "Galaxy Buds3 FE", FwPattern = "SM-R420", BuildPrefix = "R420")]
            Buds3Fe = 11,
            [ModelMetadata(Name = "Galaxy Buds4", FwPattern = "SM-R540", BuildPrefix = "R540")]
            Buds4 = 12,
            [ModelMetadata(Name = "Galaxy Buds4 Pro", FwPattern = "SM-R640", BuildPrefix = "R640")]
            Buds4Pro = 13,
            [ModelMetadata(Name = "Galaxy Buds On", FwPattern = "SM-U600", BuildPrefix = "U600")]
            BudsOn = 14
        }

        [CompiledEnum]
        public enum DeviceIds
        {
            Unknown = 0,
            
            [AssociatedModel(Models.Buds)] Buds = 257,
            [AssociatedModel(Models.Buds)] BudsUnknown = 14336, // NOTE: Unknown device id mentioned by Samsung's device API
            
            [AssociatedModel(Models.BudsPlus)] BudsPlusBlue = 258,
            [AssociatedModel(Models.BudsPlus)] BudsPlusPink = 259,
            [AssociatedModel(Models.BudsPlus)] BudsPlusBlack = 260,
            [AssociatedModel(Models.BudsPlus)] BudsPlusWhite = 261,
            [AssociatedModel(Models.BudsPlus)] BudsPlusThomBrown = 262,
            [AssociatedModel(Models.BudsPlus)] BudsPlusRed = 263,
            [AssociatedModel(Models.BudsPlus)] BudsPlusDeepBlue = 264,
            [AssociatedModel(Models.BudsPlus)] BudsPlusOlympic = 265, // NOTE: Unreleased color
            [AssociatedModel(Models.BudsPlus)] BudsPlusPurple = 266,
        
            [AssociatedModel(Models.BudsLive)] BudsLiveBlack = 278,
            [AssociatedModel(Models.BudsLive)] BudsLiveWhite = 279,
            [AssociatedModel(Models.BudsLive)] BudsLiveBronze = 280,
            [AssociatedModel(Models.BudsLive)] BudsLiveRed = 281,
            [AssociatedModel(Models.BudsLive)] BudsLiveBlue = 282,
            [AssociatedModel(Models.BudsLive)] BudsLiveThomBrown = 283,
            [AssociatedModel(Models.BudsLive)] BudsLiveGrey = 284,
        
            [AssociatedModel(Models.BudsPro)] BudsProBlack = 298,
            [AssociatedModel(Models.BudsPro)] BudsProSilver = 299,
            [AssociatedModel(Models.BudsPro)] BudsProViolet = 300,
            [AssociatedModel(Models.BudsPro)] BudsProWhite = 301,
        
            [AssociatedModel(Models.Buds2)] Buds2White = 313,
            [AssociatedModel(Models.Buds2)] Buds2Black = 314,
            [AssociatedModel(Models.Buds2)] Buds2Yellow = 315, // NOTE: Unreleased color
            [AssociatedModel(Models.Buds2)] Buds2Green = 316,
            [AssociatedModel(Models.Buds2)] Buds2Violet = 317,
            [AssociatedModel(Models.Buds2)] Buds2ThomBrown = 318,
            [AssociatedModel(Models.Buds2)] Buds2MaisonKitsune = 319,
            [AssociatedModel(Models.Buds2)] Buds2AbsoluteBlack = 320,
            [AssociatedModel(Models.Buds2)] Buds2Grey = 321,
            [AssociatedModel(Models.Buds2)] Buds2Unknown = 14337, // NOTE: Unknown device id mentioned by Samsung's device API
        
            [AssociatedModel(Models.BudsCore)] BudsCoreOnyx = 322,
            [AssociatedModel(Models.BudsCore)] BudsCoreWhite = 323,
            
            [AssociatedModel(Models.Buds2Pro)] Buds2ProUnknown = 325, // Unused? Official app handles this as gray implicitly
            [AssociatedModel(Models.Buds2Pro)] Buds2ProGrey = 326,
            [AssociatedModel(Models.Buds2Pro)] Buds2ProWhite = 327,
            [AssociatedModel(Models.Buds2Pro)] Buds2ProViolet = 328,
        
            [AssociatedModel(Models.BudsFe)] BudsFeGraphite = 330,
            [AssociatedModel(Models.BudsFe)] BudsFeWhite = 331,
            
            [AssociatedModel(Models.Buds3)] Buds3Silver = 333,
            [AssociatedModel(Models.Buds3)] Buds3White = 334,
            [AssociatedModel(Models.Buds3Pro)] Buds3ProSilver = 340,
            [AssociatedModel(Models.Buds3Pro)] Buds3ProWhite = 341,
            
            [AssociatedModel(Models.Buds3Fe)] Buds3FeSilver = 347,
            [AssociatedModel(Models.Buds3Fe)] Buds3FeWhite = 348,
  
            [AssociatedModel(Models.Buds4)] Buds4Black = 355,
            [AssociatedModel(Models.Buds4)] Buds4White = 356,
            
            [AssociatedModel(Models.Buds4Pro)] Buds4ProBlack = 359,
            [AssociatedModel(Models.Buds4Pro)] Buds4ProWhite = 360,
            [AssociatedModel(Models.Buds4Pro)] Buds4ProApricot = 361,

            [AssociatedModel(Models.BudsOn)] BudsOnBlack = 363,
            [AssociatedModel(Models.BudsOn)] BudsOnWhite = 364,
            [AssociatedModel(Models.BudsOn)] BudsOnBeige = 365
        }

        [CompiledEnum]
        public enum PlacementStates
        {
            [LocalizableDescription(Keys.PlacementDisconnected)]
            Disconnected = 0,
            [LocalizableDescription(Keys.PlacementWearing)]
            Wearing = 1,
            [LocalizableDescription(Keys.PlacementNotWearing)]
            Idle = 2,
            [LocalizableDescription(Keys.PlacementInCase)]
            Case = 3,
            [LocalizableDescription(Keys.PlacementDisconnected)]
            ClosedCase = 4,
            
            // Custom states
            [LocalizableDescription(Keys.PlacementCharging)]
            Charging = 100
        }

        [CompiledEnum]
        public enum LegacyWearStates
        {
            [LocalizableDescription(Keys.EventNone)]
            None = 0,
            [LocalizableDescription(Keys.Right)]
            R = 1,
            [LocalizableDescription(Keys.Left)]
            L = 16,
            [LocalizableDescription(Keys.Both)]
            Both = 17
        }
        
        [CompiledEnum]
        public enum DevicesInverted
        {
            [LocalizableDescription(Keys.Left)]
            L = 1,
            [LocalizableDescription(Keys.Right)]
            R = 0
        }
        
        [CompiledEnum]
        public enum Devices
        {
            [LocalizableDescription(Keys.Left)]
            L = 0,
            [LocalizableDescription(Keys.Right)]
            R = 1
        }
        
        public enum SppRoleStates
        {
            Done = 0,
            Changing = 1,
            Unknown = 2
        }
        
        [CompiledEnum]
        public enum NoiseControlModes
        {
            [LocalizableDescription(Keys.Off)]
            Off = 0,
            [LocalizableDescription(Keys.MainpageAmbientSound)]
            AmbientSound = 2,
            [LocalizableDescription(Keys.Anc)]
            NoiseReduction = 1,
            [LocalizableDescription(Keys.Adaptive)]
            Adaptive = 3
        }
   
        [CompiledEnum]
        public enum BudsLightingStyle
        {
            [LocalizableDescription(Keys.BudsLightingStyleSteady)]
            Steady = 1,
            [LocalizableDescription(Keys.BudsLightingStyleBlinking)]
            Blinking = 2,
            [LocalizableDescription(Keys.BudsLightingStyleFade)]
            Fade = 3
        }

        /// <summary>
        /// Noise control modes that are cycled through by the touch-and-hold gesture.
        /// Values are bitmasks matching the Buds3+ protocol:
        /// Ambient=1, Adaptive=2, Off=4, ANC=8. Only combinations of two or
        /// more modes are valid cycle configurations.
        /// </summary>
        [CompiledEnum]
        public enum NoiseControlCycleModes
        {
            [LocalizableDescription(Keys.TouchpadNoiseControlModeAncOff)]
            AncOff = 12,
            [LocalizableDescription(Keys.TouchpadNoiseControlModeAncAmb)]
            AncAmb = 9,
            [LocalizableDescription(Keys.TouchpadNoiseControlModeAmbOff)]
            AmbOff = 5,
            [LocalizableDescription(Keys.TouchpadNoiseControlModeAncAdaptive)]
            AncAdaptive = 10,
            [LocalizableDescription(Keys.TouchpadNoiseControlModeAmbAdaptive)]
            AmbAdaptive = 3,
            [LocalizableDescription(Keys.TouchpadNoiseControlModeAdaptiveOff)]
            AdaptiveOff = 6,
            [LocalizableDescription(Keys.TouchpadNoiseControlModeAncAmbOff)]
            AncAmbOff = 13,
            [LocalizableDescription(Keys.TouchpadNoiseControlModeAncAdaptiveAmb)]
            AncAdaptiveAmb = 11,
            [LocalizableDescription(Keys.TouchpadNoiseControlModeAncAdaptiveOff)]
            AncAdaptiveOff = 14,
            [LocalizableDescription(Keys.TouchpadNoiseControlModeAmbAdaptiveOff)]
            AmbAdaptiveOff = 7,
            [LocalizableDescription(Keys.TouchpadNoiseControlModeAll)]
            All = 15,
            [IgnoreDataMember, LocalizableDescription(Keys.Unknown)]
            Unknown = 0
        }
        
        [CompiledEnum]
        public enum TouchOptions
        {
            [LocalizableDescription(Keys.TouchoptionVoice)]
            VoiceAssistant,
            [LocalizableDescription(Keys.TouchoptionQuickambientsound)]
            QuickAmbientSound,
            [LocalizableDescription(Keys.TouchoptionVolume)]
            Volume,
            [LocalizableDescription(Keys.TouchoptionAmbientsound)]
            AmbientSound,
            [LocalizableDescription(Keys.Anc)]
            Anc,
            [LocalizableDescription(Keys.TouchoptionSwitchNoisecontrols)]
            NoiseControl,
            [LocalizableDescription(Keys.TouchoptionSpotify)]
            SpotifySpotOn,
            [IgnoreDataMember, LocalizableDescription(Keys.TouchoptionCustom)]
            OtherL,
            [IgnoreDataMember, LocalizableDescription(Keys.TouchoptionCustom)]
            OtherR,
            [LocalizableDescription(Keys.Off)]
            Off
        }
        
        public enum ClientDeviceTypes
        {
            Samsung = 1,
            Other = 2
        }
        
        public enum EqPresets
        {
            BassBoost = 0,
            Soft = 1,
            Dynamic = 2,
            Clear = 3,
            TrebleBoost = 4
        }
        
        public enum AmbientTypes
        {
            Default = 0,
            VoiceFocus = 1
        }
        
        [CompiledEnum]
        public enum DynamicTrayIconModes
        {
            [LocalizableDescription(Keys.SettingsDynTrayModeOff)]
            Disabled = 0,
            [LocalizableDescription(Keys.SettingsDynTrayModeBatteryMin)]
            BatteryMin = 1,
            [LocalizableDescription(Keys.SettingsDynTrayModeBatteryAvg)]
            BatteryAvg = 2
        }

        [CompiledEnum]
        public enum BatteryHistoryTimeSpans
        {
            [LocalizableDescription(Keys.BattHistLastHour)]
            LastHour = 1,
            [LocalizableDescription(Keys.BattHistLast6Hours)]
            Last6Hours = 6,
            [LocalizableDescription(Keys.BattHistLast12Hours)]
            Last12Hours = 12,
            [LocalizableDescription(Keys.BattHistLast24Hours)]
            Last24Hours = 24,
            [LocalizableDescription(Keys.BattHistLast3Days)]
            Last3Days = 72,
            [LocalizableDescription(Keys.BattHistLast7Days)]
            Last7Days = 168
        }
        
        [CompiledEnum]
        public enum BatteryHistoryOverlays
        {
            [LocalizableDescription(Keys.BattHistOverlayNone)]
            None,
            [LocalizableDescription(Keys.BattHistOverlayNoiseControls)]
            NoiseControls,
            [LocalizableDescription(Keys.BattHistOverlayWearing)]
            Wearing,
            [LocalizableDescription(Keys.BattHistOverlayHostDevice)]
            HostDevice
        } 
        
        [CompiledEnum]
        public enum BatteryHistoryTools
        {
            [LocalizableDescription(Keys.BattHistToolsPanAndZoom)]
            PanAndZoom,
            [LocalizableDescription(Keys.BattHistToolsMeasureTime)]
            MeasureTime,
            [LocalizableDescription(Keys.BattHistToolsMeasureBattery)]
            MeasureBattery
        }
    }
}
