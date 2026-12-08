# PSX Horror Textures for Industrial Service Tunnels

Build low-poly utility tunnels, pump rooms, freight yards and the service spaces around them. The pack includes 123 distinct seamless materials in 14 families, with a shared palette of damp concrete, glazed enamel, oxidized metals and weathered utility surfaces.

## Contents

- `textures/<family>/<material>/` contains 123 base colors, 123 tangent-space OpenGL normal maps, 123 roughness maps and 123 height maps. All are 256 × 256 PNG.
- `textures_native_low/<family>/` contains 123 native 64 × 64 RGB base colors in a 15-bit palette with ordered dithering. This is a second export of the same 123 materials.
- `decals/` contains 66 straight-alpha 128 × 128 RGBA PNGs across four groups. Includes seepage, surface damage and repairs, plant controls, identification tags and worksite markings.
- `manifest.json` indexes each file, material family, decal group, source and a suggested real-world size for one UV repeat.
- `demo/service-tunnels.blend` contains five editable, fixed first-person preview scenes with embedded maps. A second camera in the maintenance workshop shows applied decals up close. The demo was built and rendered with Blender 4.5 LTS and Cycles.

The 14 families are asphalt, brick, carpet, ceiling, concrete, ground, metal, organic deposits, roof, rubber, stone, tile, wallpaper and wood. See the manifest for individual surfaces.

## Import

Set wrap to Repeat for every surface map. Treat base color as sRGB and normal, roughness and height as linear data. Height is white-high. Use nearest filtering for the 64 px base colors. Nearest with mipmaps is a practical starting point for camera movement. Linear filtering suits the 256 px lighting maps. An albedo-only unlit material works for a stricter PSX aesthetic.

- **Godot 4** — Assign albedo, enable and assign Normal and Roughness on a StandardMaterial3D, and choose a nearest texture filter for the low-resolution look. The normals use OpenGL orientation.
- **Unity** — Import normals as Normal Map and flip green if the target shader uses DirectX normals. If a shader expects smoothness, use `1 - roughness` and pack it in the channel required by that shader.
- **Unreal Engine** — Use the normal-map import preset and enable Flip Green Channel for the default DirectX convention. Disable sRGB on roughness and height.
- **Blender** — Use Non-Color for data maps, route the normal through a Normal Map node, and select Closest on the 64 px color node.

Grates, louvers and mesh include opaque color and relief. Use separate geometry for cutout silhouettes or through holes. Use Clamp and alpha compositing for decals.

## License and origin

See `LICENSE.txt` for game and production use. Three base colors use OpenAI ImageGen with authored seam cleanup and derived surface maps. The remaining 120 materials and all 66 decals are original procedural artwork. Preview images are rendered from the included scenes.
