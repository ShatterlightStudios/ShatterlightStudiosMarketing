# Changelog

## 1.5.0 - 2026-12-13
- Capsule rig: new **Library_Header** format (920x430), separate from the store Header.
- Capsule rig: new **Library_Logo** logo-only target (`CapsuleRig.Target.logoOnly`, `SteamFormats.Format.Logo`). It renders the UI canvases alone on transparent, trimmed to the logo and fitted to 1280x720 touching one side (`LogoCapture`). It re-renders at the final scale rather than resampling. The inspector previews it over a checkerboard.
- Rig inspector: **Add Missing Formats** adds new formats to existing rigs. Each new target copies the framing, FOV and UI settings of a target with the same size.
- `ShotCapture.RenderUi` takes `pixelScale` to render a layout at another resolution.

## 1.4.0 - 2026-11-11
- Capsule rig: new **Particle Time** (default 2 s). Edit-mode renders and previews fast-forward every active particle system by that long first (`ParticleFreeze`), so fire, smoke and embers show up instead of rendering empty. Play mode is unchanged.

## 1.3.0 - 2026-11-04
- New **Image Resizer** window (Tools > Shatterlight > Marketing > Image Resizer): batch-resizes PNG/JPG files, keeping aspect ratio, by percentage, width, height or fit-within a box. Works on files inside or outside the project; reads raw files so import settings don't affect quality.
- New `MarketingPaths.Resized` (`<project>/Marketing/Resized`), the resizer's default output.

## 1.2.1 - 2026-11-02
- Fix: Include UI laid canvases out at the Game view's scale, so logos came out the wrong size (huge in small formats like Header). Each canvas is now laid out for the format's own size, redoing its CanvasScaler maths (Scale With Screen Size, Constant Pixel Size), as a world-space canvas filling the capture camera for one render.
- New per-format **UI Canvases** list: render only these canvases for that format (inactive ones are switched on just for the render). Lets each format have its own logo layout.

## 1.2.0 - 2026-11-02
- Capsule rig: **Include UI** per format (plus All/None buttons). Screen-space canvases, such as a logo on an overlay canvas, are moved onto the capture camera for one render (`OverlayUiCapture`), drawn without post-processing, composited over the beauty and also written as `_ui.png`. `_actors.png` never carries UI. Previews show the UI too.
- `ShotCapture.Capture` takes `includeUi`; new `RenderUi` and `RenderWithUi`.
- New rigs tick Include UI for every format except Library Hero and Page Background (`SteamFormats.Format.Ui`).

## 1.1.0 - 2026-11-02
- Capsule rig: **Frame From Game View** per format and **Frame All From Game View**. Copies the camera the Game view shows (the main camera in edit mode, the marketing fly cam in play mode).
- New `gameViewFit` on `CapsuleRig` (Contain, Match Height, Match Width) refits FOV for formats of a different shape. Contain keeps everything the Game view shows.
- Framing done in play mode is replayed onto the scene's capsule cameras when play mode stops (`GameViewFraming`).

## 1.0.1 - 2026-10-31
- Marketing mode flies its own camera (a copy of the main camera's settings, tagged MainCamera) and freezes the game's camera in place. Games that turn the player toward the main camera no longer turn the player while you fly.
- Cinemachine look components (`CinemachineInputAxisController`, `CinemachineInputProvider`) are paused too, so the game's view hasn't drifted when you leave.

## 1.0.0 - 2026-10-31
- First package release. The tools moved out of Profit or Peril (`Assets/_Project/Scripts/Marketing`) with their script GUIDs kept, so existing settings, shot lists, puppets and capsule rigs still load.
- Game-specific code replaced by hooks: `MarketingHooks.Player` (`IMarketingSubject`) for the local player, `MarketingHooks.Entered`/`Exited`, and `PuppetMaker.TintReaders` for player colours.
- Works without Cinemachine (its brain is found by name).
