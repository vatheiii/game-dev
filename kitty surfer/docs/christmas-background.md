# Christmas background implementation

The gameplay scene starts in the existing daytime forest. At 200 world units of
forward travel, ThemeTransition begins a five-second change in sunlight, fog and
snowfall. This uses distance from the run's starting position, independently of
score and the fish multiplier. GameManager advances the transition only during
active gameplay. Pause and its resume countdown freeze it through scaled time.

At the midpoint, all three existing sections switch scenery and seasonal item
appearances. Recycled sections inherit the active theme. Replay reloads the
daytime scene. The scenery switch is discrete while lighting and snowfall blend.

WinterScenery builds render-only scenery beneath each recycled section. It uses
the team's Pine1, Cottage1, Snowman and Fence_1 assets, normalized to consistent
heights and placed outside the lanes. The winter floor matches the existing
100-unit forest floor footprint. The running surface and collision geometry stay
in place. Decorative lights from the concept image are not implemented.

SeasonalAppearance fits the team's gem sphere and star visuals to the original
boulder and fish bounds. The sphere uses the snow material from snow_middle.
The full snow_middle prefab contains track planes, so those planes are excluded.
The original collider, object tag, obstacle placement and pickup effect remain
responsible for gameplay. Scripts and colliders on visual copies are disabled.

## Validation

- The pure ThemeProgress checks passed for the 200 m boundary, five-second
  duration, zero time during pause, completion clamp, one-shot behavior and reset.
- All gameplay C# scripts compiled against the local Unity and package assemblies.
- ThemeTransitionTest includes Play Mode coverage for timing, reset, scene wiring,
  and preservation of gameplay colliders and tags.
- All three Play Mode tests passed in the open Unity Editor, including the existing
  pause/resume test and both theme tests. Batch startup remains unavailable here.
- A paused Christmas preview showed pink materials on the imported scenery.
  Pine1, Cottage1, Fence1 and SnowMan materials were converted from the built-in
  shader to URP Lit, preserving their texture maps. The corrected preview displayed
  textured snowy trees and fences, snowballs and golden stars without pink scenery.
- Assets/Editor/ThemePreview.cs adds a Tools menu command for inspecting Christmas
  while paused in Play Mode. It does not change the production distance trigger.

## Remaining verification

Inspect moving snowfall and the midpoint switch during an uninterrupted run.
Refine the snowball silhouette and scenery composition after team review.
Collect a star and contact a snowball to confirm the existing rules in play.
Check pause during the transition, countdown, game over and replay.
Verify snowfall in a Windows build, where shader stripping can differ from Editor.
The shared Google report still needs its 500 m descriptions updated to 200 m.
