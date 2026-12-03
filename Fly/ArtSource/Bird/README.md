# Bird animation source

`BirdAnimations.blend` is the editable Blender file for the current bird rig. It contains the textured model, armature, imported Glide and Fly actions, `BirdDive_TuckedWings`, and `BirdBoost_PowerStroke`. The in-game model remains `Assets/Art/Bird/BirdRig.fbx`; Unity reads Dive and Boost from separate animation FBXs.

To adjust Boost, open `BirdAnimations.blend`, select **Armature**, enter **Pose Mode**, and select `BirdBoost_PowerStroke` in the **Dope Sheet → Action Editor**. The action runs from frames **1–28** at **30 fps**. Frame 4 raises the wings, frame 11 drives them down, frame 22 partly streamlines them, and frame 28 returns to Glide. Save the `.blend`, then export **Armature** and **model** to `../../Assets/Art/Bird/BirdBoost.fbx` with **Selected Objects** and **Bake Animation** enabled. Disable **NLA Strips**, **All Actions**, and **Add Leaf Bones**. The model root must be included so Unity's animation paths match the gameplay bird.

`build_boost.py` generated the initial Boost action and master file from `BirdDive.blend`. It overwrites the Boost action if rerun, so after making manual edits in Blender, export from `BirdAnimations.blend` directly. `render_boost.py` renders preview frames from the open Blender file.

## Earlier Dive source

Open `BirdDive.blend` in Blender. It contains the textured bird, its armature, the original imported actions, and the editable `BirdDive_TuckedWings` action. The preview camera shows the tucked pose. `BirdDive-preview.png`, `BirdDive-rear.png`, and `BirdDive-top.png` show the current pose from three angles.

To adjust the tuck:

1. Select **Armature**, enter **Pose Mode**, and choose `BirdDive_TuckedWings` in the **Dope Sheet → Action Editor**.
2. At frames **1** and **2**, rotate `LeftShoulder` and `RightShoulder` to change the wing sweep. Adjust `LeftArm`, `RightArm`, or the forearms for smaller feather changes. Keep the two sides mirrored and key the changed rotations at both frames so the held pose stays still.
3. Save the `.blend` file. Select both **Armature** and **model**, then export an FBX to `../../Assets/Art/Bird/BirdDive.fbx` with **Selected Objects** and **Bake Animation** enabled. Disable **NLA Strips**, **All Actions**, and **Add Leaf Bones**. Keep both objects in the export: Unity needs the model root for the animation's bone paths to match the gameplay bird. Unity reimports the updated animation automatically.

The Unity `BirdFlight` Animator uses the exported `BirdDive` clip. The original `BirdRig.fbx` and its glide and fly animations remain the gameplay model and base animations.
