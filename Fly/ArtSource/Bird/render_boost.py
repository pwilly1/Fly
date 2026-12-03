from pathlib import Path

import bpy

source = Path(__file__).resolve().parent
scene = bpy.context.scene
scene.render.image_settings.file_format = "PNG"
scene.render.resolution_percentage = 75
for frame, label in [(4, "windup"), (11, "stroke"), (22, "streamline")]:
    scene.frame_set(frame)
    scene.render.filepath = str(source / f"BirdBoost-{label}.png")
    bpy.ops.render.render(write_still=True)
    print(f"PREVIEW={scene.render.filepath}")
