"""Build an editable boost action on the existing bird rig and export it for Unity.

Run from Blender with BirdAnimations.blend open:
    blender -b BirdAnimations.blend --python build_boost.py
"""

from pathlib import Path

import bpy
from mathutils import Quaternion


SOURCE_DIR = Path(__file__).resolve().parent
PROJECT_DIR = SOURCE_DIR.parent.parent
BLEND_OUTPUT = SOURCE_DIR / "BirdAnimations.blend"
FBX_OUTPUT = PROJECT_DIR / "Assets" / "Art" / "Bird" / "BirdBoost.fbx"
ACTION_NAME = "BirdBoost_PowerStroke"

armature = bpy.data.objects["Armature"]
model = bpy.data.objects["model"]
scene = bpy.context.scene


def find_action(suffix):
    return next(action for action in bpy.data.actions if action.name.endswith(suffix))


def sample(action, frame):
    armature.animation_data.action = action
    scene.frame_set(frame)
    return {
        bone.name: (
            bone.location.copy(),
            bone.rotation_quaternion.copy(),
            bone.scale.copy(),
        )
        for bone in armature.pose.bones
    }


glide = sample(find_action("BirdGlide"), 1)
upstroke = sample(find_action("BirdFly"), 31)
power_stroke = sample(find_action("BirdFly"), 13)
tucked = sample(find_action("BirdDive_TuckedWings"), 1)


def blend_pose(first, second, amount, emphasize=1.0):
    pose = {}
    for name, (location, rotation, scale) in first.items():
        other_location, other_rotation, other_scale = second[name]
        rotation = rotation.slerp(other_rotation, amount)
        if name in {"LeftArm", "RightArm", "LeftForeArm", "RightForeArm"}:
            base_rotation = first[name][1]
            delta = base_rotation.inverted() @ rotation
            axis, angle = delta.to_axis_angle()
            rotation = base_rotation @ Quaternion(axis, angle * emphasize)
        pose[name] = (
            location.lerp(other_location, amount),
            rotation,
            scale.lerp(other_scale, amount),
        )
    return pose


def tuck_wings(base, wing_pose):
    """Keep the gliding body and draw only the wing joints inward."""
    wing_bones = {
        "LeftShoulder", "RightShoulder",
        "LeftArm", "RightArm",
        "LeftForeArm", "RightForeArm",
        "LeftFrontFoot", "RightFrontFoot",
        "LeftFrontToeBase", "RightFrontToeBase",
    }
    return {
        name: (location, wing_pose[name][1], scale) if name in wing_bones
        else (location, rotation, scale)
        for name, (location, rotation, scale) in base.items()
    }


full_tuck = tuck_wings(glide, tucked)
poses = [
    (1, glide),
    (4, blend_pose(glide, upstroke, 1.0, 1.2)),
    (9, blend_pose(glide, power_stroke, 1.0, 1.45)),
    (13, blend_pose(glide, full_tuck, 0.5)),
    (17, full_tuck),
    (28, full_tuck),
]

old_action = bpy.data.actions.get(ACTION_NAME)
if old_action is not None:
    bpy.data.actions.remove(old_action)

boost = bpy.data.actions.new(ACTION_NAME)
boost.use_fake_user = True
armature.animation_data.action = boost
for frame, pose in poses:
    scene.frame_set(frame)
    for name, (location, rotation, scale) in pose.items():
        bone = armature.pose.bones[name]
        bone.location = location
        bone.rotation_quaternion = rotation
        bone.scale = scale
        bone.keyframe_insert(data_path="location", frame=frame, group=name)
        bone.keyframe_insert(data_path="rotation_quaternion", frame=frame, group=name)
        bone.keyframe_insert(data_path="scale", frame=frame, group=name)

scene.render.fps = 30
scene.frame_start = 1
scene.frame_end = 28
scene.frame_set(9)
bpy.ops.wm.save_as_mainfile(filepath=str(BLEND_OUTPUT), check_existing=False)

bpy.ops.object.select_all(action="DESELECT")
armature.select_set(True)
model.select_set(True)
bpy.context.view_layer.objects.active = armature
bpy.ops.export_scene.fbx(
    filepath=str(FBX_OUTPUT),
    use_selection=True,
    object_types={"ARMATURE", "MESH"},
    add_leaf_bones=False,
    bake_anim=True,
    bake_anim_use_nla_strips=False,
    bake_anim_use_all_actions=False,
)

print(f"BOOST_ACTION={boost.name} FRAMES={scene.frame_start}-{scene.frame_end}")
print(f"BLEND={BLEND_OUTPUT}")
print(f"FBX={FBX_OUTPUT}")
