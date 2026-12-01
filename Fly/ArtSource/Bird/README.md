# Bird dive pose

Open `BirdDive.blend` in Blender. It contains the textured bird, its armature, the original imported actions, and the editable `BirdDive_TuckedWings` action. The preview camera shows the tucked pose. `BirdDive-preview.png`, `BirdDive-rear.png`, and `BirdDive-top.png` show the current pose from three angles.

To adjust the tuck:

1. Select **Armature**, enter **Pose Mode**, and choose `BirdDive_TuckedWings` in the **Dope Sheet → Action Editor**.
2. At frames **1** and **2**, rotate `LeftShoulder` and `RightShoulder` to change the wing sweep. Adjust `LeftArm`, `RightArm`, or the forearms for smaller feather changes. Keep the two sides mirrored and key the changed rotations at both frames so the held pose stays still.
3. Save the `.blend` file. Select both **Armature** and **model**, then export an FBX to `../../Assets/Art/Bird/BirdDive.fbx` with **Selected Objects** and **Bake Animation** enabled. Disable **NLA Strips**, **All Actions**, and **Add Leaf Bones**. Keep both objects in the export: Unity needs the model root for the animation's bone paths to match the gameplay bird. Unity reimports the updated animation automatically.

The Unity `BirdFlight` Animator uses the exported `BirdDive` clip. The original `BirdRig.fbx` and its glide and fly animations remain the gameplay model and base animations.
