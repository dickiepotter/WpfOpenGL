using OpenTK.Graphics.OpenGL;
using WpfOpenGL.Core;

namespace WpfOpenGL.Demos;

/// <summary>
/// A spinning cube wrapped in a single texture loaded from a <c>.bmp</c> via <see cref="TextureLibrary"/> —
/// the original <c>OpenTKTextureCube</c> / <c>OpenTKControlTextureCube</c> demo.
/// </summary>
internal sealed class TexturedCubeDemo : IGlDemo
{
    private TextureLibrary? _textures;

    public string Name => "Textured cube";

    public void Load()
    {
        GL.Enable(EnableCap.DepthTest);
        GL.Disable(EnableCap.Lighting);

        _textures = new TextureLibrary();
        _textures.Add("ground.bmp");
    }

    public void Render(int width, int height, double seconds)
    {
        GL.ClearColor(0.07f, 0.08f, 0.09f, 1f);
        GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

        GlView.Perspective(width, height);
        GlView.TiltedCamera();
        GL.Rotate(seconds * 30.0, 0.0, 1.0, 0.0);

        TextureLibrary.Enable();
        _textures!.Bind("ground");
        Cube.DrawTextured();
        TextureLibrary.Disable();
    }

    public void Unload() => _textures?.Dispose();
}
