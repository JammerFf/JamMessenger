using System;
using System.IO;
using System.Numerics;
using System.Text;
using System.Text.Json;
using Messenger.Configuration;

internal static class XimImportTests
{
    internal static void Run()
    {
        var current = new ExamplePreferences();
        var channel = new ExampleChannel();
        using var fake = JsonDocument.Parse("""
            {
              "Tabs": true,
              "PrintDate": false,
              "TransMin": 0.6,
              "TransMax": -1,
              "IncomingTellSound": "Sound02",
              "DefaultSize": {"X":640,"Y":480},
              "MessageTimestampFormat": "HH:mm",
              "PMLMaxLines": 1000,
              "QuietRoomMatesWords": "do not import",
              "LogStorageFolder": "do not import",
              "AutoSavedMessages": ["do not import"],
              "ProxySettings":{"Host":"do not import"},
              "DefaultChannelCustomization": {
                "AutoOpenTellIncoming": false,
                "ColorFromMessage":{"X":1,"Y":0.2,"Z":0.4,"W":1},
                "SuppressDMs":true
              },
              "$type":"This metadata must have no effect"
            }
            """);
        Check(XimPreferences.Copy(fake.RootElement, current, channel) == 8);
        Check(current.Tabs && !current.PrintDate && current.TransMin == 0.6f && current.TransMax == 1f);
        Check(current.IncomingTellSound == Sound.Sound02 && current.DefaultSize == new Vector2(640, 480));
        Check(current.MessageTimestampFormat == "HH:mm" && current.PMLMaxLines == 5);
        Check(current.QuietRoomMatesWords == "keep" && current.LogStorageFolder == "local");
        Check(current.AutoSavedMessages.Length == 1 && current.AutoSavedMessages[0] == "keep");
        Check(!channel.AutoOpenTellIncoming && channel.ColorFromMessage == new Vector4(1f, 0.2f, 0.4f, 1f) && !channel.SuppressDMs);
        using var missing = JsonDocument.Parse("""{"Tabs":"true","IncomingTellSound":999,"DateFormat":"%","Unknown":1}""");
        Check(XimPreferences.Copy(missing.RootElement, current, channel) == 0 && current.Tabs && current.DateFormat == "D");

        var root = Path.Combine(Path.GetTempPath(), "JamMessengerImportTests-" + Guid.NewGuid().ToString("N"));
        var stock = Path.Combine(root, "Messenger");
        Directory.CreateDirectory(stock);
        try
        {
            var legacy = Path.Combine(root, "Messenger.json");
            var modern = Path.Combine(stock, "DefaultConfig.json");
            Check(XimPreferences.FindStockConfig(root) == null);
            File.WriteAllText(legacy, "{}", new UTF8Encoding(true));
            Check(XimPreferences.FindStockConfig(root) == legacy);
            using(var doc = XimPreferences.Read(legacy)) Check(doc.RootElement.ValueKind == JsonValueKind.Object);
            File.WriteAllText(modern, "{\"Tabs\":true}");
            Check(XimPreferences.FindStockConfig(root) == modern);
            using(var doc = XimPreferences.Read(modern)) Check(doc.RootElement.GetProperty("Tabs").GetBoolean());
            Check(File.ReadAllText(legacy) == "{}" && File.ReadAllText(modern) == "{\"Tabs\":true}");
            File.WriteAllText(modern, "[]");
            try { using var bad = XimPreferences.Read(modern); throw new Exception("Invalid JSON root accepted."); }
            catch(InvalidDataException) { }
        }
        finally
        {
            File.Delete(Path.Combine(stock, "DefaultConfig.json"));
            File.Delete(Path.Combine(root, "Messenger.json"));
            Directory.Delete(stock);
            Directory.Delete(root);
        }
        Console.WriteLine("XIM import fixture checks passed.");
    }

    private static void Check(bool success)
    {
        if(!success) throw new Exception("XIM import fixture check failed.");
    }

    private enum Sound { None, Sound01, Sound02 }
    private sealed class ExamplePreferences
    {
        public bool Tabs = false;
        public bool PrintDate = true;
        public float TransMin = 0.5f;
        public float TransMax = 1f;
        public Sound IncomingTellSound = Sound.Sound01;
        public Vector2 DefaultSize = new(300, 200);
        public string MessageTimestampFormat = "HH:mm:ss";
        public string DateFormat = "D";
        public int PMLMaxLines = 5;
        public string QuietRoomMatesWords = "keep";
        public string LogStorageFolder = "local";
        public string[] AutoSavedMessages = ["keep"];
    }
    private sealed class ExampleChannel
    {
        public bool AutoOpenTellIncoming = true;
        public Vector4 ColorFromMessage = Vector4.One;
        public bool SuppressDMs = false;
    }
}
