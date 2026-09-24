using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace mailMorph.Services;

public static class ExplorerIntegrationService
{
    private const string MsgMenuKey = @"Software\Classes\SystemFileAssociations\.msg\shell\mailMorph";
    private const string EmlMenuKey = @"Software\Classes\SystemFileAssociations\.eml\shell\mailMorph";
    private const string DirectoryMenuKey = @"Software\Classes\Directory\shell\mailMorph";

    public static bool IsRegistered()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(MsgMenuKey);
            return key != null;
        }
        catch
        {
            return false;
        }
    }

    public static void SetRegistration(bool enable)
    {
        try
        {
            var exePath = Process.GetCurrentProcess().MainModule?.FileName;
            if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath))
            {
                exePath = Assembly.GetExecutingAssembly().Location;
                if (exePath.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                {
                    exePath = Path.ChangeExtension(exePath, ".exe");
                }
            }

            if (enable)
            {
                RegisterKey(MsgMenuKey, "Mit mailMorph konvertieren", exePath);
                RegisterKey(EmlMenuKey, "Mit mailMorph konvertieren", exePath);
                RegisterKey(DirectoryMenuKey, "E-Mails in mailMorph laden (rekursiv)", exePath);
            }
            else
            {
                UnregisterKey(@"Software\Classes\SystemFileAssociations\.msg\shell", "mailMorph");
                UnregisterKey(@"Software\Classes\SystemFileAssociations\.eml\shell", "mailMorph");
                UnregisterKey(@"Software\Classes\Directory\shell", "mailMorph");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Failed to set explorer integration: {ex.Message}");
        }
    }

    private static void RegisterKey(string subKeyPath, string menuText, string exePath)
    {
        using var key = Registry.CurrentUser.CreateSubKey(subKeyPath);
        if (key != null)
        {
            key.SetValue(string.Empty, menuText);
            key.SetValue("Icon", $"\"{exePath}\",0");

            using var cmdKey = key.CreateSubKey("command");
            cmdKey?.SetValue(string.Empty, $"\"{exePath}\" \"%1\"");
        }
    }

    private static void UnregisterKey(string parentPath, string keyName)
    {
        using var parent = Registry.CurrentUser.OpenSubKey(parentPath, writable: true);
        parent?.DeleteSubKeyTree(keyName, throwOnMissingSubKey: false);
    }
}
