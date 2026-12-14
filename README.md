# Shatterlight Marketing Tools (`com.shatterlightstudios.marketing`)

Screenshots, trailer footage and Steam capsules from gameplay, for any Shatterlight Unity 6 URP project, single player or multiplayer. Nothing in the package knows about a specific game; games plug in through two small hooks (see *Hooking up a game*).

The marketing tools are built for one person working from gameplay only. They have four parts:

- **Marketing mode (F8 in play mode):** a free camera that takes over the main camera, with HUD hiding, pause and slow motion, a look boost for dark levels, saved shots, and hi-res capture. It's available in the editor, development builds, and any build started with `-marketing`. It does nothing until you press F8.
- **Puppets:** posed copies of the player (or any enemy or prop) with every gameplay, network and physics script stripped, for staged shots.
- **Capsule rig:** one camera per Steam capsule size. Each format gets its own framing and renders from edit mode to exact pixel sizes. Covers the store capsules and every library asset (Capsule, Header, Hero, and a transparent Logo).
- **Image Resizer:** batch-resizes PNG/JPG files (screenshots, logos, key art) while keeping their aspect ratio, so no outside site is needed.

Output goes to `<project>/Marketing/` in the editor (outside `Assets`, so nothing is imported) or to `persistentDataPath/Marketing` in builds. Add `Marketing/` to the Plastic ignore list.

## Installing in a project

The package needs Unity 6, URP and the Input System (Active Input Handling set to *Input System* or *Both*). Cinemachine is optional.

Pick one way to install it:
- **Embedded:** copy the folder into the project's `Packages/` folder. Unity picks it up on its own. Each project gets its own copy, so copy it again after changes.
- **One shared copy:** keep the folder somewhere every project can reach (a studio tools repo next to the game repos), then use **Package Manager > + > Install package from disk** and pick its `package.json`. The manifest gets a `file:` path, and every project uses the same files.
- **Git:** put the package in a git repo and use **Install package from git URL**. Projects update when you change the version or the lock.

Then run **Tools > Shatterlight > Marketing > Setup**, add `Marketing/` (the output folder next to `Assets`) to source control's ignore list, and press **F8** in play mode.

## Hooking up a game

Everything works without this. Two optional hooks make it better:

1. **The local player (runtime).** First-person games usually hide the player's head or the whole body from its own camera. Give marketing mode an `IMarketingSubject` so the free camera sees the player whole, and **B** can hide it:
   ```csharp
   public sealed class MyGameMarketingPlayer : IMarketingSubject
   {
       [RuntimeInitializeOnLoadMethod]
       private static void Hook() => MarketingHooks.Player = new MyGameMarketingPlayer();

       public void OnMarketingEnter() { /* show head, turn shadows on */ }
       public void OnMarketingExit()  { /* back to first person, unhide */ }
       public bool Hidden { get; set; } // hide or show the player's renderers
   }
   ```
   `MarketingHooks.Entered` and `Exited` are for anything else, such as pausing the game's own systems or hiding custom UI the HUD hider misses.

2. **Player colours on puppets (editor).** Register a reader so puppets keep the source's tint renderer, slots and palette:
   ```csharp
   [InitializeOnLoad]
   static class MyGamePuppetTint
   {
       static MyGamePuppetTint() => PuppetMaker.TintReaders.Add(Read);

       static bool Read(GameObject root, out PuppetTint tint) { /* find the renderer, fill tint */ }
   }
   ```

Profit or Peril's versions are `Assets/_Project/Scripts/Players/SbbMarketingSubject.cs` and `Assets/_Project/Scripts/Editor/Tools/SbbPuppetTint.cs`.

## Current state

| File | What it does |
|---|---|
| `MarketingMode` | Boots itself. F8 enters and exits. Ticks its modules in `LateUpdate` after gameplay. Draws the F1 overlay, which never appears in captures. |
| `Modules/FreeCamModule` | Flies the leased main camera on unscaled time. Tab switches to cinematic easing. |
| `Modules/PresentationModule` | Blocks gameplay input and hides HUD canvases and UI Toolkit documents. Handles pause and the 1, ½, ¼ and 0.1 time scales. Tells `MarketingHooks.Player` to show itself from outside, and B hides it. |
| `Modules/LookModule` | A top-priority global volume. Adds exposure on top of the level's own post exposure, multiplies fog density, and handles bokeh depth of field (DOF) and a soft spot light on the camera. |
| `Modules/ShotModule` | Bookmarks in a `ShotList`, F12 capture, Shift+F12 with an actor cutout, and F11 batch re-shoot. |
| `Utilities/MainCameraLease` | Flies a separate marketing camera that copies the main camera's settings, and freezes the game's camera and its Cinemachine brain (found by name, no dependency) until exit. Games that turn the player toward the main camera stay still. |
| `Utilities/ShotCapture` | Renders any camera to PNG at any size (URP render request) with optional 2x supersampling. Swaps temporal AA (TAA) for SMAA during the render. It can also write `_actors.png`, which is the beauty pass with alpha cut from an actors-only pass. |
| `Utilities/ParticleFreeze` | Particle systems don't run in edit mode. For one capture, fast-forwards every active root particle system by the rig's **Particle Time**, then clears them. Does nothing in play mode. |
| `Utilities/LogoCapture` | Library Logo: renders the logo canvas alone on transparent, trims to the logo's pixels, and re-renders the layout at the scale that makes it exactly 1280 wide or 720 tall (whichever it hits first). It doesn't resample, so text stays sharp. |
| `Utilities/OverlayUiCapture` | For one render, turns screen-space canvases into a world-space canvas filling the capture camera, laid out for the format's size (CanvasScaler maths redone), then puts them back. Used by Include UI. |
| `Utilities/GameplayInputBlocker`, `HudVisibility` | Undo-able input and UI hiding. |
| `Shots/ShotList` (SO) | Saved camera pose, FOV and look (exposure, fog, DOF, light) per slot. |
| `Staging/MarketingPuppet` | Suit colour, a held pose (any clip at a normalized time, via a PlayableGraph) and lights on. Works in edit and play mode. |
| `Staging/CapsuleRig`, `SteamFormats` | Capsule cameras and Steam's current sizes, including Library Header (920x430) and Library Logo (logo-only target, fits 1280x720). |
| `MarketingHooks`, `IMarketingSubject` | How a game hands over its local player and hears when marketing mode starts and stops. |
| `Utilities/SceneQuery` | Finds scene components the same way on every Unity 6 version. |
| `Editor/ImageResizer`, `ImageResizeSettings`, `ImageResizerWindow` | Image Resizer: core (load raw file, GPU halving downscale, encode), settings + aspect-ratio maths (`TargetSize`), and the window. Editor-only and wrapped in `#if UNITY_EDITOR`. |
| `Editor/*` | Setup, Make Puppet (with `TintReaders` for game colours), Create Capsule Rig, the rig inspector, and `GameViewFraming` (Frame From Game View, kept across play mode). |

## Keys (marketing mode)

| Group | Keys |
|---|---|
| Mode | **F8** on/off · **F1** overlay: help → status → hidden (hide it before recording with OBS or Recorder) |
| Camera | **WASD** move · **Q/E** down/up · **Shift** fast · **Ctrl** slow · **Scroll** speed · **Alt+Scroll** FOV · **Z/X** roll · **R** level · **Tab** cinematic easing |
| Scene | **H** HUD · **P** pause · **T** time scale · **B** hide/show my body |
| Look | **-/=** exposure · **[ ]** fog · **0** reset both · **L** camera light · **G** depth of field · **F** focus on what's at screen centre |
| Shots | **1-9** go to shot · **Ctrl+1-9** save shot · **F12** capture · **Shift+F12** capture plus `_actors.png` · **F11** capture every shot in the list |

In multiplayer, pause and time scale are meant for a solo host: with other people connected, only your clock changes. In single player they freeze the whole game.

## Configuring

- **`Resources/Marketing/MarketingSettings`** (made by *Setup* in `Assets/_Project/Resources/Marketing`, or `Assets/Marketing/Resources/Marketing` in projects without `_Project`):
  - Capture size: default 3840x2160. Steam takes 1920x1080 or larger; 4K downsizes cleanly.
  - Supersample.
  - Actor layers.
  - Settle frames before each batch shot.
  - The active **Shot List**.
  - Camera speeds and easing.
  - Exposure and fog steps.
  - DOF aperture and focal length.
  - Camera light.
- **Shot lists** (`_Project/ScriptableObjects/Marketing/Shots_*.asset`, or `Assets/Marketing/Shots`): make one per location, such as `Shots_Hub` or `Shots_Level2`, and set the one you're shooting in the settings.
  - Each shot has a name (used as the file name), a slot (1-9, or 0 for F11-only), a **Capture** tick and its pose and look.
  - Saving in play mode writes straight to the asset, so shots survive leaving play mode.
  - Procedurally generated levels only match their shots with the same seed. Note the seed in the list's Notes field.
- **Image Resizer** (**Tools > Shatterlight > Marketing > Image Resizer**):
  - Add images by dragging them in (Project window or File Explorer), **Add File**, **Add Folder** (not recursive) or **Add Selection** (selected textures). Each row shows `source → target` size.
  - **Mode:** *Percentage*; *Width* (height follows); *Height* (width follows); *Fit Within* (largest size inside Max Width × Max Height, e.g. 1920×1080 for Steam screenshots).
  - **Allow Upscale** is off by default, so smaller images keep their size.
  - **Output:** PNG or JPG (quality slider), a file suffix (default `_resized`), and the folder: `<project>/Marketing/Resized` by default, a picked folder, or **Next To Source**. Next To Source with an empty suffix overwrites the originals (the window warns).
  - Settings are kept per machine (`EditorPrefs`).
- **MarketingActor layer:** puppets go on it, and cutouts render only it. If a camera or light uses an explicit culling mask rather than Everything, tick the layer there too.

## Extending

- **New marketing-mode feature:** subclass `MarketingModule` (Enter, Exit, Tick, Help, Status), then add it in `MarketingMode.Awake`. Exit must undo everything the module changed. Read devices directly (`Keyboard.current`), because gameplay actions are disabled.
- **Include UI** (per capsule format): renders screen-space canvases, such as a logo canvas, on top of the shot without post-processing, and writes `_ui.png` (the UI alone, transparent) next to it. Each canvas is laid out as if the screen were that format's size, so what you see in a Game view set to that resolution is what renders. Keep it off for the Library Hero (Steam wants no text there).
- **Logo per format** (**UI Canvases** on each target): one 16:9 layout can't suit a 2.66:1 Small and a 5:6 Vertical. Make one canvas per shape, for example `Logo_Wide` (Header, Main, Event Cover), `Logo_Tall` (Vertical, Library Capsule) and `Logo_Small`, leave the extra ones inactive, and drag each into the matching targets' UI Canvases list. Inactive canvases are switched on just for their render. Empty list = every active screen-space canvas. To design one, add a custom Game view size for the format (e.g. 748x896), turn that canvas on, lay it out, then turn it off again.
- **Particle Time** (on the rig, default 2 s): fire, smoke and embers are fast-forwarded this long before each edit-mode render and preview, so they show up. Raise it for slow effects that need time to fill in, or set 0 to turn it off. Particles use random seeds, so each format gets slightly different flames. Effects driven by your own scripts (not particle systems) still won't animate in edit mode; render those in play mode.
- **Game View Fit** (on the rig): how Frame From Game View fits a 16:9 Game view into other shapes. *Contain* (default) keeps everything in view, so tall formats gain headroom for the logo and wide ones gain sides. *Match Height* keeps the Game view's vertical FOV; *Match Width* keeps its horizontal FOV.
- **Library Header** (920x430): its own target, so it can differ from the store Header (Steam falls back to the store Header if you skip it). **Add Missing Formats** starts it with the Header camera's framing and UI settings.
- **Library Logo** (logo-only target): make a `Logo_Library` canvas with only the logotype (and logomark if you have one), no tagline or other words. Lay it out in a 1280x720 Game view, leave it inactive, and put it in the Library_Logo target's **UI Canvases**. Render writes `Library_Logo_WxH.png`, transparent and trimmed, where W is 1280 or H is 720. Glows and shadows count as part of the logo. Camera framing doesn't matter for this target. You pick its position (bottom left, top, middle or bottom centre) in Steam's preview tool after uploading.
- **New capsule size:** add a line to `SteamFormats.Capsules` (`logo: true` for a trimmed transparent logo). Existing rigs get it from **Add Missing Formats** on the rig inspector, which copies framing from any target with the same size.
- **Image Resizer:** new mode → add to `ResizeMode`, handle it in `ImageResizeSettings.TargetSize`, add its fields in `ImageResizerWindow.DrawSizeSettings`. New format → add to `ResizeFormat` and handle it in `ImageResizer.Resize`/`OutputPath`. Presets (e.g. Steam screenshot sizes) → a ScriptableObject holding an `ImageResizeSettings` plus a dropdown in the window that copies it in. From scripts, call `ImageResizer.Resize(path, settings)` directly. Keep new editor files inside `#if UNITY_EDITOR`.
- **Keeping more components on puppets:** add a namespace to `PuppetMaker.KeptNamespaces`, or a type to `Keep`.
- **Changes to the package:** bump `version` in `package.json` and add a line to `CHANGELOG.md`, so each project can tell which version it has.

---

# Workflow (any game)

1. **Setup** once per project. Install **Recorder** from Package Manager for 4K/60 captures.
2. **Scout:** play, press **F8**, fly to each composition, and press **Ctrl+1–9**. Keep one shot list per location and rename the shots, since the names become the file names. Lift exposure and thin fog for dark scenes; they should still read as dark at thumbnail size.
3. **Screenshots:** **F11** captures the whole list at 4K. Re-run it after art changes. Keep 8–10, put the best four first, and check each one at 600 px wide.
4. **Trailer footage:** record real play in OBS, plus fly-throughs with **Tab** (cinematic easing), **H** (no HUD) and **F1** twice (overlay hidden), and staged shots with Timeline, Cinemachine, puppets and Recorder.
5. **Capsules:** stage puppets in a scene, **Create Capsule Rig**, frame each format on its own (**Frame From Scene View**, or **Frame From Game View** to copy the Game view camera, including the F8 fly cam in play mode), **Render All**. Either tick **Include UI** to bake in a logo canvas, or add the logo in an image editor. Library Logo renders from its logo canvas on its own. On rigs made before 1.5.0, press **Add Missing Formats** first. For logo-behind-characters depth, stack the render, then `_ui.png`, then `_actors.png`. No calls to action, review quotes or award text on capsules.
6. **Resize** anything that needs a smaller copy (screenshots for social posts, logos, press-kit images) with the **Image Resizer**.
7. **Upload** in Steamworks > Edit Store Page > Graphical Assets. Sizes must be exact to the pixel.

Each game can keep its own shot plan next to its code. Profit or Peril's is `Assets/_Project/MARKETING.md`.
