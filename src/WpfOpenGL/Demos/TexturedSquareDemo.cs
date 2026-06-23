using OpenTK.Graphics.OpenGL;
using WpfOpenGL.Core;

namespace WpfOpenGL.Demos;

/// <summary>
/// A single textured quad under an orthographic projection — the original
/// <c>OpenTKControlTextureSquare</c> demo, which showed the control's non-perspective projection mode.
/// </summary>
internal sealed class TexturedSquareDemo : IGlDemo
{
    private TextureLibrary? _textures;

    public string Name => "Textured square (orthographic)";

    public void Load()
    {
        GL.Disable(EnableCap.DepthTest);
        GL.Disable(EnableCap.Lighting);

        _textures = new TextureLibrary();
        _textures.Add("ground.bmp");
    }

    public void Render(int width, int height, double seconds)
    {
        GL.ClearColor(0.07f, 0.08f, 0.09f, 1f);
        GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

        GlView.Orthographic(width, height, extent: 12);

        TextureLibrary.Enable();
        _textures!.Bind("ground");
        GL.Color3(1f, 1f, 1f);

        GL.Begin(PrimitiveType.Quads);
        GL.TexCoord2(0f, 0f); GL.Vertex3(-10f, -10f, 0f);
        GL.TexCoord2(1f, 0f); GL.Vertex3(10f, -10f, 0f);
        GL.TexCoord2(1f, 1f); GL.Vertex3(10f, 10f, 0f);
        GL.TexCoord2(0f, 1f); GL.Vertex3(-10f, 10f, 0f);
        GL.End();

        TextureLibrary.Disable();
    }

    public void Unload() => _textures?.Dispose();
}
