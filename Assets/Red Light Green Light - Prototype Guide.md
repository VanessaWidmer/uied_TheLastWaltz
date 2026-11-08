# Red Light, Green Light

A self-contained Unity 6 URP prototype. The course is saved into the starter scene. If you need to regenerate it, use **Red Light Game → Build Scene Preview** from the Unity menu, then save the scene. Press **Play** to begin a round.

## Controls

- **WASD** or **arrow keys**: move along the course
- **Left Shift**: sprint
- **Left Ctrl** or **C**: crouch
- **R**: restart after victory or game over

## Round

Move along the dark, abandoned course and collect the floating golden music notes while the music box plays and its ballerina spins. When the music stops and the ballerina snaps around, freeze or get fully behind a barricade. The ballerina checks line of sight from her head toward several points on the runner; solid barricades block those checks. Getting spotted costs one health point, triggers the blood vignette, and briefly stuns the runner. Reach the ground-level finish stripe before the 90-second timer ends.

The scene uses the Ballora model in `Assets/Models`, generated music-box and course props, built-in UI, and a short procedural music-box lullaby. The HUD and audio cues are added when Play mode starts.
