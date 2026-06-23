using OpenTK.Graphics.OpenGL;
using WpfOpenGL.Core;

namespace WpfOpenGL.Demos;

/// <summary>A spinning cube with a solid colour per face — the original <c>OpenTKCube</c> demo.</summary>
internal sealed class ColourCubeDemo : IGlDemo
{
    public string Name => "Colour cube";

    public void Load()
    {
        GL.Enable(EnableCap.DepthTest);
        GL.Disable(EnableCap.Texture2D);
        GL.Disable(EnableCap.Lighting);
    }

    public void Render(int width, int height, double seconds)
    {
        GL.ClearColor(0.07f, 0.08f, 0.09f, 1f);
        GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

        GlView.Perspective(width, height);
        GlView.TiltedCamera();
        GL.Rotate(seconds * 30.0, 0.0, 1.0, 0.0);

        Cube.DrawColoured();
    }

    public void Unload()
    {
    }
}
