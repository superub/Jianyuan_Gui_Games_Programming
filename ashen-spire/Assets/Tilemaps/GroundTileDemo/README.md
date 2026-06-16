# Ground Tile Demo

The `GroundTile_*.png` files in this folder are demo tiles sliced from `Assets/Art/Generated/ground_chroma.png`.

They are standalone practice assets and do not modify the current main map or gameplay code.

## Easiest Setup

Return to Unity, wait for scripts to finish compiling, then click:

`Tools > Ashen Spire > Ground Tiles > Create Demo Tiles`

This automatically:

- Sets all `GroundTile_*.png` files to `Sprite (2D and UI)`.
- Sets `Pixels Per Unit` to `16`.
- Sets `Filter Mode` to `Point`.
- Disables compression.
- Generates matching `Tile` assets in `Assets/Tilemaps/GroundTileDemo/Tiles`.

If you want to view a standalone sample scene, click:

`Tools > Ashen Spire > Ground Tiles > Create Demo Scene`

It additionally creates:

`Assets/Scenes/GroundTileDemo.unity`

The scene contains a `Grid`, a `Tilemap`, and a short painted ground sample.

## Manual Tile Palette Practice

1. Open `Window > 2D > Tile Palette`.
2. Create a new palette, for example `GroundDemoPalette`.
3. Drag the Tile assets from `Assets/Tilemaps/GroundTileDemo/Tiles` into the palette.
4. Create a new `Grid`.
5. In the `Hierarchy`, right-click:

`2D Object > Tilemap > Rectangular`

6. Select the Tilemap and paint ground with the Tile Palette like a brush.

## Suggested Practice

- Paint a flat road.
- Build a small step.
- Build a platform with height variation.
- Mix different ground tiles to reduce repetition.

## Production Map Tips

- `Ground` works well as a Tilemap.
- Props such as pillars, statues, chests, and gravestones are usually better as separate Sprites.
