using OpenTK.Graphics.OpenGL;

namespace WpfOpenGL.Core;

/// <summary>
/// Fixed-function projection and camera helpers, written with the legacy matrix stack
/// (<c>glFrustum</c>, <c>glOrtho</c>, <c>glTranslate</c>, <c>glRotate</c>). OpenTK 4 dropped GLU, so
/// these replace <c>gluPerspective</c>/<c>gluLookAt</c> with the underlying GL calls directly.
/// </summary>
internal static class GlView
{
    /// <summary>Sets a perspective projection (and the matching viewport), leaving the modelview reset.</summary>
    public static void Perspective(int width, int height, double near = 1, double far = 64, double fovDegrees = 45)
    {
        height = Math.Max(1, height);
        GL.Viewport(0, 0, Math.Max(1, width), height);

        GL.MatrixMode(MatrixMode.Projection);
        GL.LoadIdentity();

        var aspect = width / (double)height;
        var top = near * Math.Tan(fovDegrees * Math.PI / 360.0);   // fov/2 in radians
        var right = top * aspect;
        GL.Frustum(-right, right, -top, top, near, far);

        GL.MatrixMode(MatrixMode.Modelview);
        GL.LoadIdentity();
    }

    /// <summary>Sets an orthographic projection that keeps <paramref name="extent"/> units visible vertically.</summary>
    public static void Orthographic(int width, int height, double extent = 12, double near = -1, double far = 1)
    {
        height = Math.Max(1, height);
        GL.Viewport(0, 0, Math.Max(1, width), height);

        GL.MatrixMode(MatrixMode.Projection);
        GL.LoadIdentity();

        var aspect = width / (double)height;
        GL.Ortho(-extent * aspect, extent * aspect, -extent, extent, near, far);

        GL.MatrixMode(MatrixMode.Modelview);
        GL.LoadIdentity();
    }

    /// <summary>
    /// Applies a simple "look down from above" camera — the modelview equivalent of the originals'
    /// <c>Matrix4.LookAt(0, 5, 5, 0, 0, 0, 0, 1, 0)</c>: back off, then tilt down.
    /// </summary>
    public static void TiltedCamera(double distance = 7.07, double pitchDegrees = 45)
    {
        GL.Translate(0.0, 0.0, -distance);
        GL.Rotate(pitchDegrees, 1.0, 0.0, 0.0);
    }
}
