using OpenTK.Graphics.OpenGL;

namespace WpfOpenGL.Core;

/// <summary>Immediate-mode unit cube (corners at ±1), drawn either flat-coloured or texture-mapped.</summary>
internal static class Cube
{
    // The six face colours of the original OpenTKCube demo, as RGB triples.
    private static readonly (float R, float G, float B)[] FaceColours =
    {
        (0.75f, 0.75f, 0.75f), // silver       — back
        (0.94f, 1.00f, 0.94f), // honeydew     — bottom
        (1.00f, 0.89f, 0.71f), // moccasin     — left
        (0.80f, 0.36f, 0.36f), // indian red   — front
        (0.86f, 0.44f, 0.58f), // pale violet  — top
        (0.13f, 0.55f, 0.13f), // forest green — right
    };

    // The six faces as four corners each (wound for outward-facing quads).
    private static readonly float[][,] Faces =
    {
        new[,] { { -1f, -1f, -1f }, { -1f, 1f, -1f }, { 1f, 1f, -1f }, { 1f, -1f, -1f } }, // back
        new[,] { { -1f, -1f, -1f }, { 1f, -1f, -1f }, { 1f, -1f, 1f }, { -1f, -1f, 1f } }, // bottom
        new[,] { { -1f, -1f, -1f }, { -1f, -1f, 1f }, { -1f, 1f, 1f }, { -1f, 1f, -1f } }, // left
        new[,] { { -1f, -1f, 1f }, { 1f, -1f, 1f }, { 1f, 1f, 1f }, { -1f, 1f, 1f } },     // front
        new[,] { { -1f, 1f, -1f }, { -1f, 1f, 1f }, { 1f, 1f, 1f }, { 1f, 1f, -1f } },     // top
        new[,] { { 1f, -1f, -1f }, { 1f, 1f, -1f }, { 1f, 1f, 1f }, { 1f, -1f, 1f } },     // right
    };

    private static readonly float[,] Uv = { { 0, 0 }, { 0, 1 }, { 1, 1 }, { 1, 0 } };

    /// <summary>Draws the cube with a solid colour per face.</summary>
    public static void DrawColoured()
    {
        GL.Begin(PrimitiveType.Quads);
        for (var f = 0; f < Faces.Length; f++)
        {
            var (r, g, b) = FaceColours[f];
            GL.Color3(r, g, b);
            for (var v = 0; v < 4; v++)
                GL.Vertex3(Faces[f][v, 0], Faces[f][v, 1], Faces[f][v, 2]);
        }
        GL.End();
    }

    /// <summary>Draws the cube textured with whatever texture is currently bound (all faces the same).</summary>
    public static void DrawTextured()
    {
        GL.Color3(1f, 1f, 1f);
        GL.Begin(PrimitiveType.Quads);
        for (var f = 0; f < Faces.Length; f++)
        {
            for (var v = 0; v < 4; v++)
            {
                GL.TexCoord2(Uv[v, 0], Uv[v, 1]);
                GL.Vertex3(Faces[f][v, 0], Faces[f][v, 1], Faces[f][v, 2]);
            }
        }
        GL.End();
    }

    /// <summary>Draws one face by index (0–5), for demos that bind a different texture per face.</summary>
    public static void DrawFace(int face)
    {
        GL.Begin(PrimitiveType.Quads);
        for (var v = 0; v < 4; v++)
        {
            GL.TexCoord2(Uv[v, 0], Uv[v, 1]);
            GL.Vertex3(Faces[face][v, 0], Faces[face][v, 1], Faces[face][v, 2]);
        }
        GL.End();
    }
}
