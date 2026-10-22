# Hosting OpenGL in WPF

> A walk-through of putting a live **OpenGL** viewport inside a **WPF** window using OpenTK 4's
> official `GLWpfControl`. It consolidates six early "OpenGL-in-WPF" experiments into one app with a
> demo selector, and keeps their classic **fixed-function, immediate-mode** rendering so the graphics
> ideas stay front-and-centre.

*By Richard Potter. The source discussed here lives in this repository under `src/WpfOpenGL/`.*

| | | |
| :---: | :---: | :---: |
| ![Colour cube](docs/images/colour-cube.png) | ![Textured cube](docs/images/library-cube.png) | ![Lit sphere](docs/images/sphere.png) |
| Flat-coloured cube | Per-face textures from a named library | Lit, textured sphere |

**Contents**

- [Introduction](#introduction)
- [Where this came from](#where-this-came-from)
- [The modern way to host GL in WPF](#the-modern-way-to-host-gl-in-wpf)
- [One control, many demos](#one-control-many-demos)
- [Technique 1 — immediate-mode, fixed-function GL](#technique-1--immediate-mode-fixed-function-gl)
- [Technique 2 — loading a texture with Bitmap + LockBits](#technique-2--loading-a-texture-with-bitmap--lockbits)
- [Technique 3 — a named texture library](#technique-3--a-named-texture-library)
- [Technique 4 — a sphere without GLU](#technique-4--a-sphere-without-glu)
- [Running it](#running-it)
- [Gotchas worth knowing](#gotchas-worth-knowing)
- [Going further](#going-further)
- [Summary](#summary)
- [History](#history)

---

## Introduction

A `Viewport3D` (see the companion *WpfCube* repo) is WPF's *own* retained-mode 3D. But sometimes you
want **real OpenGL** — the same GL you'd write in a game — living inside an ordinary WPF window
alongside buttons, menus and data binding. This repo is about that: a genuine GL context, rendered by
your own GL calls, composited into the WPF visual tree.

It gathers six small experiments that each poked at one corner of the problem — getting a context,
texturing, a texture cache, a non-perspective view, a lit sphere — and rebuilds them on the modern
stack as a single app you can click through.

## Where this came from

The originals (c. 2010) hosted OpenTK **3.x**'s *WinForms* `GLControl` inside a WPF `WindowsFormsHost`,
or wrapped that in a bespoke `OpenTKControl` user control. It worked, but it dragged WinForms into a
WPF app and leaned on a hand-rolled control to paper over the seam. One demo went back further still, to
the long-dead **CsGL** binding and `gluSphere`.

All of that is now unnecessary. OpenTK 4 ships an official, native WPF control — **`GLWpfControl`** —
that presents a real GL context straight into the WPF tree with no WinForms host in sight. So this
port:

- drops `WindowsFormsHost` + WinForms `GLControl` and the custom `OpenTKControl` for **`GLWpfControl`**;
- drops CsGL/`gluSphere` for OpenTK 4 and a hand-built mesh;
- keeps the rendering itself **immediate-mode and fixed-function**, exactly as it was, because that is
  the part worth preserving and reading.

## The modern way to host GL in WPF

The entire "host a GL context in WPF" problem — the thing the originals needed a WinForms host and a
custom control for — is now this much XAML:

```xml
<glWpf:GLWpfControl x:Name="OpenGL" Render="OpenGL_OnRender" />
```

…and this much code to start it:

```csharp
// A 2.1 context gives the fixed-function / immediate-mode pipeline these demos rely on.
OpenGL.Start(new GLWpfControlSettings { MajorVersion = 2, MinorVersion = 1 });
```

`GLWpfControl` raises its `Render` event once per frame **with the GL context already current**, so
inside the handler you just make GL calls. That single guarantee shapes the whole design below.

## One control, many demos

Rather than six apps, there is one window with a drop-down. Each demo implements a tiny interface
([`IGlDemo`](src/WpfOpenGL/Core/IGlDemo.cs)):

```csharp
public interface IGlDemo
{
    string Name { get; }
    void Load();                                  // create GL resources
    void Render(int width, int height, double seconds);
    void Unload();                                // free them
}
```

The host's only subtlety is *when* `Load`/`Unload` may safely run. GL calls are only valid while the
context is current — which is **inside the `Render` event** — so switching demos is deferred into the
render callback rather than done from the UI thread:

```csharp
private void OpenGL_OnRender(TimeSpan delta)
{
    if (!ReferenceEquals(_pending, _current))   // a new demo was chosen from the combo box
    {
        _current?.Unload();
        _pending.Load();                        // safe: context is current here
        _current = _pending;
    }

    var (width, height) = PixelSize();
    _current!.Render(width, height, _clock.Elapsed.TotalSeconds);
}
```

## Technique 1 — immediate-mode, fixed-function GL

These demos use the old, friendly OpenGL: `GL.Begin(PrimitiveType.Quads)`, `GL.Vertex3`, `GL.Color3`,
the matrix stack. That pipeline only exists in a **compatibility** context, which is why we ask for
**GL 2.1**. OpenTK 4 still exposes it all through the `OpenTK.Graphics.OpenGL` namespace.

The one thing OpenTK 4 *doesn't* give you is **GLU** — so `gluPerspective` and `gluLookAt` are gone.
[`GlView`](src/WpfOpenGL/Core/GlView.cs) replaces them with the underlying matrix calls directly:

```csharp
var top = near * Math.Tan(fovDegrees * Math.PI / 360.0);
var right = top * aspect;
GL.Frustum(-right, right, -top, top, near, far);   // = gluPerspective(fov, aspect, near, far)
```

and the camera is just "back off, then tilt down," the modelview equivalent of the originals'
`LookAt(0, 5, 5, …)`:

```csharp
GL.Translate(0.0, 0.0, -distance);
GL.Rotate(pitchDegrees, 1.0, 0.0, 0.0);
```

## Technique 2 — loading a texture with Bitmap + LockBits

One of the things these demos preserve is a **dependency-free** way to get an image file onto the GPU:
`System.Drawing.Bitmap` + `LockBits` to get at the raw pixels, then `glTexImage2D`. No image library
required. [`TextureLibrary.LoadFromFile`](src/WpfOpenGL/Core/TextureLibrary.cs) does it, modernised in
two small ways the originals got wrong or skipped:

```csharp
using var bitmap = new Bitmap(path);
bitmap.RotateFlip(RotateFlipType.RotateNoneFlipY);          // GL's origin is bottom-left
var hasAlpha = Image.IsAlphaPixelFormat(bitmap.PixelFormat);
var lockFormat = hasAlpha ? PixelFormat.Format32bppArgb : PixelFormat.Format24bppRgb;
var glFormat   = hasAlpha ? GlPixelFormat.Bgra : GlPixelFormat.Bgr;   // match byte order, don't swap R/B
var data = bitmap.LockBits(rect, ImageLockMode.ReadOnly, lockFormat);
GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgba, data.Width, data.Height, 0,
              glFormat, PixelType.UnsignedByte, data.Scan0);
```

The fixes: it **flips** the image so textures aren't upside-down, and it uploads **BGR/BGRA** to match
how `System.Drawing` actually lays bytes out (the originals uploaded BGR data as `Rgb`, quietly swapping
red and blue).

## Technique 3 — a named texture library

Raw GL textures are just `int` handles — easy to lose track of. The third demo restores a small
convenience the originals had: a registry that loads files and binds them **by name**.

```csharp
var textures = new TextureLibrary();
textures.Add("ground.bmp");           // registered as "ground"
textures.Add("backdrop-Galaxy.png");  // registered as "backdrop-Galaxy"
…
textures.Bind("backdrop-Galaxy");     // bind by name, not by handle
```

The middle screenshot above is that demo: a cube whose faces each `Bind` a different named texture.

## Technique 4 — a sphere without GLU

The oldest demo drew a lit, textured sphere with `gluSphere`. With GLU gone,
[`TexturedSphereDemo`](src/WpfOpenGL/Demos/TexturedSphereDemo.cs) generates the sphere itself as a
latitude/longitude mesh, emitting a **normal** (for the fixed-function light) and a **texture
coordinate** at every vertex:

```csharp
var x = Math.Cos(phi) * Math.Cos(theta);
var y = Math.Sin(phi);
var z = Math.Cos(phi) * Math.Sin(theta);
GL.Normal3((float)x, (float)y, (float)z);   // on a unit sphere the position *is* the normal
GL.TexCoord2((float)u, (float)v);
GL.Vertex3((float)(radius * x), (float)(radius * y), (float)(radius * z));
```

With `GL_LIGHTING` + `GL_LIGHT0` enabled (right-hand screenshot), that's all it takes.

## Running it

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download) (or newer) on Windows, and a machine
with an OpenGL-capable GPU.

```bash
cd src/WpfOpenGL
dotnet run
```

Pick a demo from the drop-down. Each renders continuously.

### Headless capture

Any demo can be rendered to a PNG without interaction (this is how the screenshots above were made):

```bash
dotnet run -- --capture out.png --demo 2
```

`--demo N` selects the demo by index (0–4).

## Gotchas worth knowing

These each cost an afternoon if nobody tells you:

- **Ask for a compatibility context.** Immediate-mode GL (`GL.Begin`, the matrix stack) needs it; a
  GL 2.1 request gets you one. A modern core-profile context would reject every call in these demos.
- **`RenderTargetBitmap` cannot screenshot `GLWpfControl`.** The control presents GL through a
  Direct3D-interop surface that WPF's software bitmap render can't see — you get the surrounding chrome
  and a black hole where the GL should be. To capture GL output, read the framebuffer back with
  `glReadPixels` instead (which is exactly what `--capture` does).
- **Get the framebuffer size from the control's DPI-scaled size**, not from a "frame buffer width"
  property — set your `glViewport` to `ActualWidth/Height × DpiScale`, or everything renders into a
  zero-size viewport and you see nothing.
- **GL's texture origin is bottom-left**; image files are top-down. Flip on load or your textures are
  upside-down.

## Going further

- **Move to shaders.** Swap the GL 2.1 request for a 3.3 core context and replace immediate mode with
  VAOs/VBOs and a small shader — the same scenes, the modern pipeline.
- **Mipmaps & filtering.** Generate mipmaps (`GL.GenerateMipmap`) and use trilinear filtering for
  cleaner textures at distance.
- **Interaction.** Add mouse-drag rotation and wheel zoom (see *WpfCube* for the quaternion trackball).
- **Share the context with WPF controls** around the viewport — overlay HUD text or sliders that drive
  uniforms, which is the whole reason to host GL in WPF rather than a standalone window.

## Summary

Hosting real OpenGL inside WPF used to mean dragging in WinForms and a custom control. OpenTK 4's
`GLWpfControl` makes it a single element with a `Render` event that hands you a current context — so the
only code that matters is your GL. Around that, a tiny `IGlDemo` interface and a deferred load-in-render
trick let one window show off the lot: a coloured cube, file-loaded textures, a name-keyed texture
library, an orthographic quad and a lit, hand-built sphere — all in the classic fixed-function style the
originals taught.

## History

- **2026** — Consolidated and modernised to **.NET 8 / OpenTK 4 + GLWpfControl** as this tutorial.
  Ported from six TinyApps demos: `OpenTKCube`, `OpenTKTextureCube`, `OpenTKTextureUtilTextureCube`,
  `OpenTKControlTextureCube`, `OpenTKControlTextureSquare` (OpenTK 3.x + WinForms `GLControl` in a
  `WindowsFormsHost`/custom `OpenTKControl`), and `CSGLTextureDemo` (CsGL + `gluSphere`).

## Licence and disclaimer

This is a personal project by Richard Potter, shared in the hope it's useful. It's free to use under the MIT licence (see [LICENSE](LICENSE)). It's provided as is: I make no promises that it works or suits your purpose, and I take no responsibility for anything that happens from using it. It isn't a product of, or supported by, any company I work for.

The space backdrop images in `src/WpfOpenGL/Assets/` are shared with AvengerAsteroids and are largely courtesy of NASA; they keep their own terms.
