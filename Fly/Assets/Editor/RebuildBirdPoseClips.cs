using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class RebuildBirdPoseClips
{
    private const string BirdFolder = "Assets/Art/Bird/";

    [MenuItem("Fly/Bird/Rebuild Stable Pose Clips")]
    public static void Rebuild()
    {
        AnimationClip glide = FindClip(BirdFolder + "BirdRig.fbx", "BirdGlide");
        AnimationClip boost = FindClip(BirdFolder + "BirdBoost.fbx", "BirdBoost");
        AnimationClip dive = FindClip(BirdFolder + "BirdDive.fbx", "BirdDive");

        AnimationClip stableBoost = BuildClip(boost, glide, BirdFolder + "BirdBoostStable.anim");
        AnimationClip stableDive = BuildClip(dive, glide, BirdFolder + "BirdDiveStable.anim");

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(
            BirdFolder + "BirdFlight.controller");
        if (controller == null) throw new InvalidOperationException("BirdFlight controller is missing.");

        foreach (ChildAnimatorState child in controller.layers[0].stateMachine.states)
        {
            if (child.state.name == "Boost") child.state.motion = stableBoost;
            else if (child.state.name == "Dive" || child.state.name == "DodgeTuck")
                child.state.motion = stableDive;
        }

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        Debug.Log("Rebuilt bird boost and tuck clips with the original rig's bone positions.");
    }

    private static AnimationClip FindClip(string path, string name)
    {
        AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<AnimationClip>().FirstOrDefault(candidate => candidate.name.Contains(name));
        if (clip == null) throw new InvalidOperationException("Animation clip is missing: " + path);
        return clip;
    }

    private static AnimationClip BuildClip(AnimationClip source, AnimationClip glide, string path)
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip { name = System.IO.Path.GetFileNameWithoutExtension(path) };
            AssetDatabase.CreateAsset(clip, path);
        }

        foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(clip))
            AnimationUtility.SetEditorCurve(clip, binding, null);

        clip.frameRate = source.frameRate;
        clip.wrapMode = source.wrapMode;
        foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(source))
        {
            if (binding.propertyName.StartsWith("m_LocalRotation."))
                AnimationUtility.SetEditorCurve(clip, binding,
                    AnimationUtility.GetEditorCurve(source, binding));
        }

        foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(glide))
        {
            if (!binding.propertyName.StartsWith("m_LocalPosition.")
                && !binding.propertyName.StartsWith("m_LocalScale.")) continue;

            float restValue = AnimationUtility.GetEditorCurve(glide, binding).Evaluate(0f);
            AnimationCurve stable = new AnimationCurve(
                new Keyframe(0f, restValue), new Keyframe(source.length, restValue));
            AnimationUtility.SetEditorCurve(clip, binding, stable);
        }

        EditorUtility.SetDirty(clip);
        return clip;
    }
}
