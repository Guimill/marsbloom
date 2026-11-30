# MarsBloom — working standard

The user asked (2026-11-30) that every piece of work be **at least** as good as the November 2026 wreck rework (rover
Persévérance-B, Deimos-Link relay and the other sculpted wrecks). This is the method that got there. Apply it to any
model, scene or feature, not only wrecks.

## Models: sculpt them, don't stack boxes
- Build hand-made models with the SDF sculptor (`Assets/Scripts/World/ToySdf.cs`, class `Sdf`), like the base machines
  and the wrecks (`Assets/Scripts/Gameplay/WreckModels.cs`): one smooth fused surface (smooth unions `k`), never a pile
  of hard primitives.
- Start from the real anatomy of the thing (how the real object is built and attached), then layer in this order:
  1. adds: main volumes, then the joints, housings, brackets and cables that explain how parts hold together;
  2. cuts with an inside material: seams, recesses, vents, lens sockets, hollow insides, holes;
  3. paints: stripes, emblems, soot, tiles (a paint colours what was added before it; an add after a cut re-adds).
- Give every object 2-3 small story details (camera head bowed to the ground, wheels still steered, holes spelling ONU
  in Morse, a snapped blade lying beside it, an engraved plate, an error on a screen). Keep them subtle.
- Repeated or fine parts are their own sculpture: finer `cell` (0.008-0.012 m), one cache key, built once and copied
  onto every mount (see the rover wheels). Big sculptures use `BuildAsync` so loading never hitches.
- Keep features at least ~1.5 cells thick (thinner rods and blades break up). Colliders only for parts of 0.25-0.3 m+.
- Avoid: flat coloured discs or mounds on the ground (they read as plates or eggs), "dust" paint (reads as pink decals),
  thick black seams (use `Shade`), lettering lying across dark seams or rivets.

## Details sit on the real surface
- Put anything on a sculpted hull with `Sdf.March(outside, inside, ...)`. Never `Surface` from far away: outside the
  parts' boxes the field is flat and the point flies off.
- Lettering: `LetterOn` (flat or along an axis), `LetterRound` (around a drum). Check it reads upright from where
  people will see it (roll ±90).
- The distress beacon sits on the hull (`beaconSpot` / `TopOf`).
- Things on the ground are laid on the terrain and its slope (`SnapToGround`). Wires between the model and the ground
  are drawn after everything has settled (`WireLater`). Ground marks use tones close to the terrain's.

## Verify everything, every time
- Before compiling, check the editor is NOT playing with a live `EditorApplication.isPlaying` query (the MCP state can
  be stale). After compiling, read the console for errors.
- Test in Play mode with the throwaway save only (`Game.Ephemeral = true; TitleScreen.AutoStart = true;
  UI.Title = false; SceneManager.LoadScene(0)`), never the user's save.
- Look at the result: 4-angle orbit contact sheets plus close-ups from camera positions computed from the objects.
  Check numbers too: lettering offsets and normals, `TerrainCollider.Raycast` gaps, mesh and collider counts.
- Chase root causes. Example: `SnapToGround` silently did nothing because `World.I` did not exist yet during
  `WorldBuilder.Build`, fixed with `WorldBuilder.Current`. Fix, recompile and re-shoot until it is clean, then send the
  pictures.
- Stop Play mode as soon as the captures are done, and always before ending a turn.

## Rules that stay
- No spoilers: nothing hidden is named or pinned before the player finds it; no beams into the sky; minimal minimap.
- The alien saucer keeps its own machined look (don't sculpt it).
- Patch big files with a Python script written with the Write tool (shell heredocs mangle quotes and backslashes), and
  keep the file's BOM and line endings.
