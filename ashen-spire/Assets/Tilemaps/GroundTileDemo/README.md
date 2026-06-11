# Ground Tile Demo

这个文件夹里的 `GroundTile_*.png` 是从 `Assets/Art/Generated/ground_chroma.png` 切出来的瓦片演示图。

它们是单独的练习资源，不会改动你现在的主地图和已有玩法代码。

## 最省事的做法

回到 Unity，等脚本编译完成后，直接点击：

- `Tools > Ground Tile Demo > Prepare Demo Assets`

这一步会自动帮你完成：

- 把所有 `GroundTile_*.png` 设为 `Sprite (2D and UI)`
- `Sprite Mode = Single`
- `Pixels Per Unit = 32`
- `Filter Mode = Point`
- `Compression = None`
- 自动生成对应的 `Tile` 资源到 `Assets/Tilemaps/GroundTileDemo/Tiles`

如果你想直接看一个独立示例场景，再点：

- `Tools > Ground Tile Demo > Create Demo Scene`

它会额外创建：

- `Assets/Scenes/TilemapDemo.unity`

并在里面自动放一个 `Grid`、一个 `Tilemap`，再刷一小段演示地面。

## 如果你想手动演示 Tile Palette

1. 打开 `Window > 2D > Tile Palette`
2. 新建一个 Palette，比如 `GroundDemoPalette`
3. 把 `Assets/Tilemaps/GroundTileDemo/Tiles` 里的 Tile 资源拖进去
4. 新建一个 `Grid`
5. 在 `Hierarchy` 右键：
   `2D Object > Tilemap > Rectangular`
6. 选中 Tilemap，用 Tile Palette 像画笔一样刷地面

## 适合你先练的几种刷法

- 铺一条平地
- 做一个小台阶
- 做一个高低差平台
- 混用不同地砖，减少重复感

## 正式做地图时的建议

- `Ground` 适合用 Tilemap 铺
- 柱子、圣像、箱子、墓碑这类物件更适合单独放 Sprite
