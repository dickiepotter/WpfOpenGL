using OpenTK.Graphics.OpenGL;
using WpfOpenGL.Core;

namespace WpfOpenGL.Demos;

/// <summary>
/// A cube whose six faces each show a <em>different</em> named texture, bound from the
/// <see cref="TextureLibrary"/> — the original <c>OpenTKTextureUtilTextureCube</c> demo, the one that
/// showed off binding textures by name rather than juggling raw GL handles.
/// </summary>
internal sealed class TextureLibraryCubeDemo : IGlDemo
{
    private static readonly string[] FaceTextures =
    {
        "ground",          // back
        "backdrop-Galaxy", // bottom
        "backdrop-Moon",   // left
        "backdrop-Sun",    // front
        "ground",          // top
        "backdrop-Galaxy", // right
    };

    private TextureLibrary? _textures;

    public string Name => "Texture library (named, per-face)";

    public void Load()
    {
        GL.Enable(EnableCap.DepthTest);
        GL.Disable(EnableCap.Lighting);

        _textures = new TextureLibrary();
        _textures.Add("ground.bmp");
        _textures.Add("backdrop-Galaxy.png");
        _textures.Add("backdrop-Moon.png");
        _textures.Add("backdrop-Sun.png");
    }

    public void Render(int width, int height, double seconds)
    {
        GL.ClearColor(0.07f, 0.08f, 0.09f, 1f);
        GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

        GlView.Perspective(width, height);
        GlView.TiltedCamera();
        GL.Rotate(seconds * 30.0, 0.0, 1.0, 0.0);

        GL.Color3(1f, 1f, 1f);
        TextureLibrary.Enable();
        for (var face = 0; face < FaceTextures.Length; face++)
        {
            _textures!.Bind(FaceTextures[face]);
            Cube.DrawFace(face);
        }
        TextureLibrary.Disable();
    }

    public void Unload() => _textures?.Dispose();
}
