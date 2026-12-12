using System.IO;
using System.Text.Json;
using Dalamud.Interface.FontIdentifier;
using ECommons.Configuration;
using Messenger.FontControl;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace Messenger.Configuration;

internal static class XimImport
{
    internal static string Import()
    {
        try
        {
            var root = Directory.GetParent(Svc.PluginInterface.GetPluginConfigDirectory())?.FullName;
            if(root == null) return "Could not locate the Dalamud configuration folder.";
            var path = XimPreferences.FindStockConfig(root);
            if(path == null) return "No saved stock XIM settings were found.";

            using var source = XimPreferences.Read(path);
            var incoming = source.RootElement;
            var oldTabs = C.Tabs;
            var count = XimPreferences.Copy(incoming, C, C.DefaultChannelCustomization);
            var fontNote = "";
            if(incoming.TryGetProperty("UseCustomFont", out var font))
            {
                if(font.ValueKind == JsonValueKind.False)
                {
                    C.UseCustomFont = false;
                    count++;
                }
                else if(font.ValueKind == JsonValueKind.True)
                {
                    var fontPath = Path.Combine(root, "Messenger", "FontConfiguration.json");
                    if(TryReadFont(fontPath, out var spec))
                    {
                        P.FontManager.FontConfiguration.Font = spec;
                        P.FontManager.Save();
                        C.UseCustomFont = true;
                        count++;
                    }
                    else
                    {
                        fontNote = " The custom font could not be copied; choose it again in Fonts.";
                    }
                }
            }

            if(count == 0) return "No compatible preferences were found." + fontNote;
            C.TransMin = Math.Clamp(C.TransMin, 0.05f, 1f);
            C.TransMax = Math.Clamp(C.TransMax, C.TransMin, 1f);
            if(oldTabs != C.Tabs) P.Tabs(C.Tabs);
            P.ReapplyVisibilitySettings();
            EzConfig.Save();
            // The import button is drawn inside ImGui. Rebuild the font handle after this draw.
            _ = new TickScheduler(() =>
            {
                P.FontManager?.Dispose();
                P.FontManager = new();
            });
            return $"Imported {count} preferences. XIM and both chat histories were left alone." + fontNote;
        }
        catch(Exception)
        {
            return "Could not finish importing XIM settings. The stock XIM files were not changed.";
        }
    }

    private static bool TryReadFont(string path, out SingleFontSpec spec)
    {
        spec = null;
        try
        {
            if(!File.Exists(path) || new FileInfo(path).Length > 256 * 1024) return false;
            using var document = XimPreferences.Read(path);
            if(!document.RootElement.TryGetProperty("Font", out var font) || font.ValueKind != JsonValueKind.Object) return false;

            // Never honor type names outside the known Dalamud font model.
            var settings = new JsonSerializerSettings
            {
                TypeNameHandling = TypeNameHandling.Auto,
                MetadataPropertyHandling = MetadataPropertyHandling.ReadAhead,
                SerializationBinder = new FontTypesOnly(),
                MaxDepth = 24
            };
            var parsed = JsonConvert.DeserializeObject<SingleFontSpec>(font.GetRawText(), settings);
            if(parsed?.FontId == null || !float.IsFinite(parsed.SizePx) || parsed.SizePx is < 6 or > 72 ||
                !float.IsFinite(parsed.LineHeight) || parsed.LineHeight is < 0.5f or > 3 ||
                !float.IsFinite(parsed.LetterSpacing) || Math.Abs(parsed.LetterSpacing) > 24 ||
                !float.IsFinite(parsed.GlyphOffset.X) || Math.Abs(parsed.GlyphOffset.X) > 72 ||
                !float.IsFinite(parsed.GlyphOffset.Y) || Math.Abs(parsed.GlyphOffset.Y) > 72 ||
                parsed.FontNo is < 0 or > 16 ||
                parsed.GlyphRanges is { Length: > 0 }) return false;
            spec = parsed;
            return true;
        }
        catch(Exception)
        {
            return false;
        }
    }

    private sealed class FontTypesOnly : ISerializationBinder
    {
        private const string Prefix = "Dalamud.Interface.FontIdentifier.";

        public Type BindToType(string assemblyName, string typeName)
        {
            if(assemblyName != "Dalamud" || !typeName.StartsWith(Prefix, StringComparison.Ordinal))
                throw new JsonSerializationException("Unsupported font type.");
            var name = typeName[Prefix.Length..];
            if(name is not ("SingleFontSpec" or "SystemFontId" or "SystemFontFamilyId" or "GameFontAndFamilyId"
                         or "DalamudAssetFontAndFamilyId" or "DalamudDefaultFontAndFamilyId"))
                throw new JsonSerializationException("Unsupported font type.");
            return typeof(SingleFontSpec).Assembly.GetType(typeName, throwOnError: true);
        }

        public void BindToName(Type serializedType, out string assemblyName, out string typeName)
            => throw new NotSupportedException();
    }
}
