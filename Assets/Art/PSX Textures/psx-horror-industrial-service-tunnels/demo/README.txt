SERVICE TUNNELS / BLENDER PREVIEW

Open service-tunnels.blend in Blender 4.5 LTS. Choose one of the five scenes in the scene selector and render the active camera. The texture inputs are packed and the scenes are arranged for fixed first-person views.

01 • Service concourse
02 • Pump room
03 • Brick culvert
04 • Maintenance workshop
05 • Rail loading bay

The maintenance workshop also includes the “Workshop • Decal detail” camera. Set it as the active camera to render the close-up.

To render in background mode:
blender --background service-tunnels.blend --scene "01 • Service concourse" --render-output //concourse- --render-frame 1

The camera renders use native 64 px PSX base colors with nearest filtering and 256 px normal and roughness maps for lighting.
