Fix snowfall rendering in Windows builds by referencing a URP snowfall material
directly from the gameplay scene. Skip destroyed track sections during theme
cleanup to prevent errors when unloading the scene or leaving Play Mode.

Make the snowball visual round while preserving the boulder's original collider,
tag and damage behavior. Move the cottage closer to the trail, leave a clearing
in front of it and stagger the tree rows. Preserve the 200 m trigger and the
five-second lighting and snowfall transition.

Add warm emissive lights and red ornaments to selected winter trees. Their shared
meshes and materials require no real-time lights or additional collisions.

Validation covers the transition boundary, actual travel, falling particles,
pause/resume, replay, scene cleanup, obstacle colliders and snowball proportions.
The automated travel test uses accelerated simulation and test-only damage immunity.

Earlier validation reports are in docs/test-results. The round snowballs passed
the six-test editor and Windows suites before the final decoration pass.
Further tests and build checks were stopped at the user's request. The new tree
decorations have not been run or included in a fresh build.
