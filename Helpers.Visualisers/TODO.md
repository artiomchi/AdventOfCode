# Visualiser TODO

## Scene switching

`Session` draws one `IScene`. Ways to change what's shown at runtime, roughly cheapest first:

1. ~~**Settable scene**~~ (done: `Vis.Show`) – `Vis.Scene = other` (or `Vis.Show(scene)`), written by the solver thread and read by
   the window thread while the solver is parked (same hand-off as the cursor). Covers "switch to a
   non-grid render" and "switch out the map" (just a new `GridScene`).
2. ~~**Re-fit window on change**~~ (done: `Vis.Show(scene, fit: true)`) – when the new scene's `PreferredSize` differs, optionally resize the window.
   Keep opt-in so the window doesn't jump while you're looking at it.
3. ~~**User-cycled scenes**~~ (done: `Vis.Run(scenes, ...)`, Tab / Shift+Tab; `IScene.Name`, `Vis.Grid/Custom` name helpers) – `Vis.Run(scenes: [..])` with Tab to cycle; HUD shows the active scene name.
   Needs a name on `IScene` (default interface member) and a key handler in `Session.HandleKeys`.
4. **Layered scenes** – an ordered list drawn back to front (e.g. grid + overlay), each toggleable.
   Only worth it if a day needs overlays that the per-cell render can't express.

Open questions
- Should `cursor` stay a single `Point?` on `IScene.Render`, or become per-scene state?
- Should HUD speed/pause state survive a scene switch? (Currently lives in `Session`, so yes.)
- Per-cell dirty tracking in `GridScene` to skip unchanged cells at high step rates.
