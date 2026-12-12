using System;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Reflection;
using System.Text.Json;

namespace Messenger.Configuration;

internal static class XimPreferences
{
    internal const int MaxConfigBytes = 4 * 1024 * 1024;

    private static readonly string[] Fields =
    [
        "IRCStyle", "PrintDate", "MessageTimestampFormat", "DateFormat", "AutoHideCombat",
        "AutoHideDuty", "AutoReopenAfterCombat", "DisallowTransparencyHovered", "HistoryAmount",
        "DisplayedMessages", "TransMin", "TransMax", "TransDelta", "NoBringWindowToFrontIfTyping",
        "IncomingTellSound", "IncreaseSpacing", "Tabs", "ColorTitleFlashTab", "VerticalTabs",
        "ButtonSend", "ButtonInvite", "ButtonFriend", "ButtonLog", "ButtonCharaCard", "ButtonTargetPlayer",
        "LockWindowSize", "DefaultSize", "ResetSizeOnAppearing", "NoResize", "NoMove", "CloseLogout",
        "RefocusInputAfterSending", "NoFlashing", "FontNoTabs", "TabsNoWorld", "UIShowHidden",
        "UIShowGPose", "UIShowCutscene", "PMLEnable", "PMLMaxLines", "PMLScrollDown",
        "MessageLineSpacing", "MessageSpacing"
    ];

    private static readonly string[] AppearanceFields =
    [
        "AutoOpenTellIncoming", "AutoOpenTellOutgoing", "AutoFocusTellOutgoing",
        "ColorToTitle", "ColorToMessage", "ColorFromTitle", "ColorFromMessage", "ColorGeneric",
        "ColorTitleFlash", "NoUnread", "NoOutgoing"
    ];

    internal static string FindStockConfig(string configRoot)
    {
        var current = Path.Combine(configRoot, "Messenger", "DefaultConfig.json");
        if(File.Exists(current)) return current;
        var legacy = Path.Combine(configRoot, "Messenger.json");
        return File.Exists(legacy) ? legacy : null;
    }

    internal static JsonDocument Read(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var length = stream.Length;
        if(length is <= 0 or > MaxConfigBytes) throw new InvalidDataException("Config size outside supported range.");
        var bytes = new byte[(int)length];
        stream.ReadExactly(bytes);
        if(stream.ReadByte() != -1) throw new InvalidDataException("Config changed while reading.");
        ReadOnlyMemory<byte> json = bytes;
        if(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF) json = json[3..];
        var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 32 });
        if(document.RootElement.ValueKind == JsonValueKind.Object) return document;
        document.Dispose();
        throw new InvalidDataException("Config is not a JSON object.");
    }

    internal static int Copy(JsonElement source, object destination, object channelDefaults)
    {
        if(source.ValueKind != JsonValueKind.Object) return 0;
        var count = CopyFields(source, destination, Fields);
        if(source.TryGetProperty("DefaultChannelCustomization", out var channel) && channel.ValueKind == JsonValueKind.Object)
            count += CopyFields(channel, channelDefaults, AppearanceFields);
        return count;
    }

    private static int CopyFields(JsonElement source, object destination, string[] allowed)
    {
        var copied = 0;
        foreach(var name in allowed)
        {
            if(!source.TryGetProperty(name, out var item)) continue;
            var field = destination.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public);
            if(field == null || !TryValue(item, field.FieldType, name, out var value)) continue;
            field.SetValue(destination, value);
            copied++;
        }
        return copied;
    }

    private static bool TryValue(JsonElement item, Type type, string name, out object value)
    {
        value = null;
        if(type == typeof(bool) && item.ValueKind is JsonValueKind.True or JsonValueKind.False)
            value = item.GetBoolean();
        else if(type == typeof(int) && item.ValueKind == JsonValueKind.Number && item.TryGetInt32(out var n))
        {
            var valid = name switch
            {
                "HistoryAmount" or "DisplayedMessages" => n is >= 1 and <= 10000,
                "PMLMaxLines" => n is >= 1 and <= 30,
                "MessageLineSpacing" => n is >= -5 and <= 5,
                "MessageSpacing" => n is >= 0 and <= 5,
                _ => false
            };
            if(valid) value = n;
        }
        else if(type == typeof(float) && Number(item, 0, 1, out var f))
            value = f;
        else if(type == typeof(string) && item.ValueKind == JsonValueKind.String &&
                item.GetString() is { Length: > 0 and <= 100 } format && !HasControl(format))
        {
            try { _ = DateTime.Now.ToString(format, CultureInfo.InvariantCulture); value = format; }
            catch(FormatException) { }
        }
        else if(type.IsEnum)
        {
            if(item.ValueKind == JsonValueKind.Number && item.TryGetInt32(out var code))
            {
                var candidate = Enum.ToObject(type, code);
                if(Enum.IsDefined(type, candidate)) value = candidate;
            }
            else if(item.ValueKind == JsonValueKind.String && Enum.TryParse(type, item.GetString(), false, out var candidate)
                    && Enum.IsDefined(type, candidate)) value = candidate;
        }
        else if(type == typeof(Vector2) && Component(item, "X", 200, 2000, out var x) &&
                Component(item, "Y", 200, 2000, out var y))
            value = new Vector2(x, y);
        else if(type == typeof(Vector4) && Component(item, "X", 0, 1, out var r) &&
                Component(item, "Y", 0, 1, out var g) && Component(item, "Z", 0, 1, out var b) &&
                Component(item, "W", 0, 1, out var a))
            value = new Vector4(r, g, b, a);
        return value != null;
    }

    private static bool HasControl(string text)
    {
        foreach(var c in text) if(char.IsControl(c)) return true;
        return false;
    }

    private static bool Number(JsonElement item, float min, float max, out float value)
    {
        value = 0;
        return item.ValueKind == JsonValueKind.Number && item.TryGetSingle(out value) &&
            float.IsFinite(value) && value >= min && value <= max;
    }

    private static bool Component(JsonElement item, string name, float min, float max, out float value)
    {
        value = 0;
        return item.ValueKind == JsonValueKind.Object && item.TryGetProperty(name, out var part) &&
            Number(part, min, max, out value);
    }
}
