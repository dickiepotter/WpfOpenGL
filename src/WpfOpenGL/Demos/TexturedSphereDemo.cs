using OpenTK.Graphics.OpenGL;
using WpfOpenGL.Core;

namespace WpfOpenGL.Demos;

/// <summary>
/// A lit, textured sphere — the original <c>CSGLTextureDemo</c>. That demo used <c>gluSphere</c> for
/// the geometry and lighting; OpenTK 4 has no GLU, so the sphere is generated here by hand as a
/// latitude/longitude mesh with per-vertex normals and texture coordinates.
/// </summary>
internal sealed class TexturedSphereDemo : IGlDemo
{
    private const int Stacks = 32;
    private const int Slices = 32;

    private TextureLibrary? _textures;

    public string Name => "Textured sphere (lit)";

    public void Load()
    {
        GL.Enable(EnableCap.DepthTest);

        // Fixed-function lighting, as the original did with GL_LIGHT0.
        GL.Enable(EnableCap.Lighting);
        GL.Enable(EnableCap.Light0);
        GL.Enable(EnableCap.Normalize);
        GL.Light(LightName.Light0, LightParameter.Position, new[] { 5f, 5f, 10f, 1f });
        GL.Light(LightName.Light0, LightParameter.Diffuse, new[] { 1f, 1f, 1f, 1f });

        // Let the texture supply the surface colour under the light.
        GL.Enable(EnableCap.ColorMaterial);
        GL.ColorMaterial(MaterialFace.FrontAndBack, ColorMaterialParameter.AmbientAndDiffuse);

        _textures = new TextureLibrary();
        _textures.Add("ground.bmp");
    }

    public void Render(int width, int height, double seconds)
    {
        GL.ClearColor(0f, 0f, 0f, 1f);
        GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

        GlView.Perspective(width, height, near: 0.5, far: 20);
        GL.Translate(0.0, 0.0, -4.0);
        GL.Rotate(seconds * 20.0, 0.0, 1.0, 0.0);

        TextureLibrary.Enable();
        _textures!.Bind("ground");
        GL.Color3(1f, 1f, 1f);
        DrawSphere(1.4);
        TextureLibrary.Disable();
    }

    private static void DrawSphere(double radius)
    {
        for (var stack = 0; stack < Stacks; stack++)
        {
            var v0 = stack / (double)Stacks;
            var v1 = (stack + 1) / (double)Stacks;
            var phi0 = (v0 - 0.5) * Math.PI;   // latitude, -pi/2 .. pi/2
            var phi1 = (v1 - 0.5) * Math.PI;

            GL.Begin(PrimitiveType.QuadStrip);
            for (var slice = 0; slice <= Slices; slice++)
            {
                var u = slice / (double)Slices;
                var theta = u * 2.0 * Math.PI;     // longitude, 0 .. 2pi

                EmitVertex(radius, phi1, theta, u, v1);
                EmitVertex(radius, phi0, theta, u, v0);
            }
            GL.End();
        }
    }

    private static void EmitVertex(double radius, double phi, double theta, double u, double v)
    {
        var x = Math.Cos(phi) * Math.Cos(theta);
        var y = Math.Sin(phi);
        var z = Math.Cos(phi) * Math.Sin(theta);

        GL.Normal3((float)x, (float)y, (float)z);          // unit sphere → position is the normal
        GL.TexCoord2((float)u, (float)v);
        GL.Vertex3((float)(radius * x), (float)(radius * y), (float)(radius * z));
    }

    public void Unload() => _textures?.Dispose();
}
