namespace WpfOpenGL.Core;

/// <summary>
/// One selectable OpenGL demo. The host calls <see cref="Load"/> once (with the GL context current),
/// <see cref="Render"/> every frame, and <see cref="Unload"/> when switching away.
/// </summary>
public interface IGlDemo
{
    /// <summary>The name shown in the demo selector.</summary>
    string Name { get; }

    /// <summary>Create GL resources (textures, state). Called with the context current.</summary>
    void Load();

    /// <summary>Draw one frame into a framebuffer of the given pixel size; <paramref name="seconds"/> drives animation.</summary>
    void Render(int width, int height, double seconds);

    /// <summary>Release any GL resources created in <see cref="Load"/>.</summary>
    void Unload();
}
