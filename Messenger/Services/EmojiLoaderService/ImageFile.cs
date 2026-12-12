using Dalamud.Interface.Textures.TextureWraps;
using System.IO;

namespace Messenger.Services.EmojiLoaderService;
public sealed class ImageFile : IDisposable
{
    public readonly string Path;
    private volatile LoadStatus Status = LoadStatus.NotLoaded;
    private IDalamudTextureWrap Texture;
    private enum LoadStatus { NotLoaded, Loading, Loaded }
    public bool IsReady => Status == LoadStatus.Loaded;

    public ImageFile(string fullPath) => Path = fullPath;

    public void Load()
    {
        try
        {
            // Use Dalamud's image decoder for this preview; animated frames are not advanced.
            Texture = Svc.Texture.CreateFromImageAsync(File.ReadAllBytes(Path)).GetAwaiter().GetResult();
        }
        catch(Exception e)
        {
            e.Log();
        }
        finally
        {
            Status = LoadStatus.Loaded;
        }
    }

    public IDalamudTextureWrap GetTextureWrap()
    {
        if(Status == LoadStatus.NotLoaded)
        {
            Status = LoadStatus.Loading;
            S.ThreadPool.Run(Load);
        }
        return IsReady ? Texture : null;
    }

    public void Dispose() => Texture?.Dispose();
}
