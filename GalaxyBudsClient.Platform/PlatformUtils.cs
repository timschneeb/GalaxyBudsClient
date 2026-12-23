using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.InteropServices;

namespace GalaxyBudsClient.Platform;

[SuppressMessage("ReSharper", "InconsistentNaming")]
public static class PlatformUtils
{
    public enum Platforms
    {
        Windows,
        Linux,
        OSX,
        Android,
        Other
    }

    public static bool IsWindows => RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
    public static bool IsLinux => RuntimeInformation.IsOSPlatform(OSPlatform.Linux);
    public static bool IsOSX => RuntimeInformation.IsOSPlatform(OSPlatform.OSX);
    public static bool IsAndroid => RuntimeInformation.RuntimeIdentifier.Contains("android", StringComparison.OrdinalIgnoreCase);
    public static bool IsDesktop => IsWindows || IsLinux || IsOSX;
    public static bool IsRunningInFlatpak => Environment.GetEnvironmentVariable("container") == "flatpak";

    public static bool SupportsTrayIcon => IsWindows || IsLinux || IsOSX;
    public static bool SupportsAutoboot => IsWindows || IsLinux || IsOSX;
    public static bool SupportsHotkeys => IsWindows || IsLinux || IsOSX;
    public static bool SupportsHotkeysBroadcast => IsWindows || IsLinux || IsOSX;
    public static bool SupportsNotificationListener => IsLinux;
    public static bool SupportsMicaTheme => IsWindows && Environment.OSVersion.Version.Build >= 22000;
    public static bool SupportsBlurTheme => IsWindows || IsOSX || (IsLinux && Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP")?.Contains("KDE") == true);
        
    public static Platforms Platform
    {
        get
        {
            if (IsWindows)
                return Platforms.Windows;
            if (IsLinux)
                return Platforms.Linux;
            if (IsOSX)
                return Platforms.OSX;
            return IsAndroid ? Platforms.Android : Platforms.Other;
        }
    }
        
    public static string CombineDataPath(string postfix)
    {
        return Path.Combine(AppDataPath, postfix);
    }

    public static string AppDataPath =>
        $"{Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)}/GalaxyBudsClient/";
}