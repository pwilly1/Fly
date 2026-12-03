# Bird animation source

`BirdAnimations.blend` is the editable Blender file for the current bird rig. It contains the textured model, armature, imported Glide and Fly actions, `BirdDive_TuckedWings`, and `BirdBoost_PowerStroke`. The in-game model remains `Assets/Art/Bird/BirdRig.fbx`. Unity uses `BirdBoostStable.anim` and `BirdDiveStable.anim`, derived from the separate animation FBXs.

To adjust Boost, open `BirdAnimations.blend`, select **Armature**, enter **Pose Mode**, and select `BirdBoost_PowerStroke` in the **Dope Sheet → Action Editor**. The action runs from frames **1–28** at **30 fps**. Frame 4 raises the wings, frame 9 drives them down hard, frames 13–17 tuck them, and the tuck holds to frame 28. Unity's Animator blends back to Glide afterward. Save the `.blend`, then export **Armature** and **model** to `../../Assets/Art/Bird/BirdBoost.fbx` with **Selected Objects** and **Bake Animation** enabled. Disable **NLA Strips**, **All Actions**, and **Add Leaf Bones**. The model root must be included so Unity's animation paths match the gameplay bird.

After exporting either animation FBX, choose **Fly → Bird → Rebuild Stable Pose Clips** in Unity. The FBX exports contain zeroed bone positions that collapse the bird when played directly. This editor command keeps the keyed rotations and restores the original rig's bone positions in the game clips.

`build_boost.py` rebuilds the Boost action in `BirdAnimations.blend`. It overwrites that action if rerun, so after making manual edits in Blender, export from `BirdAnimations.blend` directly. `render_boost.py` renders preview frames from the open Blender file.

## Earlier Dive source

Open `BirdDive.blend` in Blender. It contains the textured bird, its armature, the original imported actions, and the editable `BirdDive_TuckedWings` action. The preview camera shows the tucked pose. `BirdDive-preview.png`, `BirdDive-rear.png`, and `BirdDive-top.png` show the current pose from three angles.

To adjust the tuck:

1. Select **Armature**, enter **Pose Mode**, and choose `BirdDive_TuckedWings` in the **Dope Sheet → Action Editor**.
2. At frames **1** and **2**, rotate `LeftShoulder` and `RightShoulder` to change the wing sweep. Adjust `LeftArm`, `RightArm`, or the forearms for smaller feather changes. Keep the two sides mirrored and key the changed rotations at both frames so the held pose stays still.
3. Save the `.blend` file. Select both **Armature** and **model**, then export an FBX to `../../Assets/Art/Bird/BirdDive.fbx` with **Selected Objects** and **Bake Animation** enabled. Disable **NLA Strips**, **All Actions**, and **Add Leaf Bones**. Keep both objects in the export: Unity needs the model root for the animation's bone paths to match the gameplay bird. After Unity reimports the FBX, choose **Fly → Bird → Rebuild Stable Pose Clips**.

The Unity `BirdFlight` Animator uses the rebuilt stable clips for Boost, Dive, and DodgeTuck. The original `BirdRig.fbx` and its glide and fly animations remain the gameplay model and base animations.
