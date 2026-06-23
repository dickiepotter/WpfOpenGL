using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using OpenTK.Graphics.OpenGL;
using GlPixelFormat = OpenTK.Graphics.OpenGL.PixelFormat;
using SdPixelFormat = System.Drawing.Imaging.PixelFormat;

namespace WpfOpenGL.Core;

/// <summary>
/// A small registry of textures loaded from image files and bound by name — a clean reproduction of
/// the original demo's <c>RPUtil.OpenTk.Textures</c> utility.
/// </summary>
/// <remarks>
/// Textures are loaded with <see cref="System.Drawing"/> <see cref="Bitmap"/> + <see cref="Bitmap.LockBits"/>,
/// the dependency-free technique those demos used (no third-party image library). A name is the file
/// name without extension, so <c>Add("ground.bmp")</c> is later bound with <c>Bind("ground")</c>.
/// </remarks>
public sealed class TextureLibrary : IDisposable
{
    private static readonly string AssetsDirectory = Path.Combine(AppContext.BaseDirectory, "Assets");

    private readonly Dictionary<string, int> _byName = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Turns on 2-D texturing for the fixed-function pipeline.</summary>
    public static void Enable() => GL.Enable(EnableCap.Texture2D);

    /// <summary>Turns 2-D texturing off again.</summary>
    public static void Disable() => GL.Disable(EnableCap.Texture2D);

    /// <summary>Loads <paramref name="fileName"/> from the Assets folder and registers it under its bare name.</summary>
    public int Add(string fileName)
    {
        var name = Path.GetFileNameWithoutExtension(fileName);
        if (_byName.TryGetValue(name, out var existing))
            return existing;

        var id = LoadFromFile(Path.Combine(AssetsDirectory, fileName));
        _byName[name] = id;
        return id;
    }

    /// <summary>Binds the named texture as the active 2-D texture.</summary>
    public void Bind(string name) => GL.BindTexture(TextureTarget.Texture2D, _byName[name]);

    /// <summary>Loads a single image file into a new GL texture and returns its id.</summary>
    public static int LoadFromFile(string path)
    {
        using var bitmap = new Bitmap(path);

        // GL's texture origin is bottom-left; image files are top-down, so flip once on load.
        bitmap.RotateFlip(RotateFlipType.RotateNoneFlipY);

        var hasAlpha = Image.IsAlphaPixelFormat(bitmap.PixelFormat);
        var lockFormat = hasAlpha ? SdPixelFormat.Format32bppArgb : SdPixelFormat.Format24bppRgb;
        var glFormat = hasAlpha ? GlPixelFormat.Bgra : GlPixelFormat.Bgr;

        var data = bitmap.LockBits(
            new Rectangle(0, 0, bitmap.Width, bitmap.Height),
            ImageLockMode.ReadOnly,
            lockFormat);

        var id = GL.GenTexture();
        GL.BindTexture(TextureTarget.Texture2D, id);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Linear);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Linear);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.Repeat);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.Repeat);

        GL.TexImage2D(
            TextureTarget.Texture2D, 0, PixelInternalFormat.Rgba,
            data.Width, data.Height, 0,
            glFormat, PixelType.UnsignedByte, data.Scan0);

        bitmap.UnlockBits(data);
        return id;
    }

    /// <summary>Deletes every texture the library created.</summary>
    public void Dispose()
    {
        foreach (var id in _byName.Values)
            GL.DeleteTexture(id);
        _byName.Clear();
    }
}
