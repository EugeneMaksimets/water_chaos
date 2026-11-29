using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace WaterChaos.EditorTools
{
    /// <summary>
    /// Builds the firefighter's "fall on the backside" and "get up" clips from key poses and adds them to
    /// AC_Firefighter as the FallSit and GetUp states (used by CharacterKnockdown for teammates).
    /// Poses are bone directions in model space (the model faces +Z, bones point along their Y axis), starting from
    /// the first frame of Idle. Menu: Water Chaos/Build Teammate Fall Animations.
    /// Batch mode: -executeMethod WaterChaos.EditorTools.TeammateFallAnimationBuilder.Build
    /// </summary>
    public static class TeammateFallAnimationBuilder
    {
        public const string FallState = "FallSit";
        public const string GetUpState = "GetUp";

        private const string ModelPath = "Assets/WaterChaos/Models/Firefighter.fbx";
        private const string ControllerPath = "Assets/WaterChaos/Animator/AC_Firefighter.controller";
        private const string FallClipPath = "Assets/WaterChaos/Animator/Firefighter_FallSit.anim";
        private const string GetUpClipPath = "Assets/WaterChaos/Animator/Firefighter_GetUp.anim";
        private const float FrameRate = 30f;

        private static readonly string[] Bones =
        {
            "Hips", "Spine", "Chest", "Neck", "Head",
            "UpperArm.L", "LowerArm.L", "UpperArm.R", "LowerArm.R",
            "UpperLeg.L", "LowerLeg.L", "Foot.L", "UpperLeg.R", "LowerLeg.R", "Foot.R",
        };

        private sealed class Pose
        {
            public readonly Dictionary<string, Quaternion> Rotations = new Dictionary<string, Quaternion>();
            public Vector3 HipsPosition;
        }

        private struct Key
        {
            public float Time;
            public Pose Pose;
            public Func<float, float> Ease;
        }

        [MenuItem("Water Chaos/Build Teammate Fall Animations")]
        public static void Build()
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            AnimationClip idle = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>()
                .First(clip => clip.name == "Idle");

            GameObject rig = UnityEngine.Object.Instantiate(model);
            try
            {
                Dictionary<string, Transform> bones = rig.GetComponentsInChildren<Transform>(true)
                    .Where(t => Bones.Contains(t.name)).ToDictionary(t => t.name);
                Dictionary<string, string> paths = bones.ToDictionary(pair => pair.Key,
                    pair => AnimationUtility.CalculateTransformPath(pair.Value, rig.transform));

                Pose stand = Capture(rig, idle, bones, _ => { });
                Pose stagger = Capture(rig, idle, bones, Stagger);
                Pose sit = Capture(rig, idle, bones, Sit);
                Pose crouch = Capture(rig, idle, bones, Crouch);

                AnimationClip fall = BuildClip(paths, new[]
                {
                    new Key { Time = 0f, Pose = stand },
                    new Key { Time = 0.15f, Pose = stagger, Ease = EaseOut },
                    // Drops like a falling body (speeds up) and stops on the ground: no bounce.
                    new Key { Time = 0.55f, Pose = sit, Ease = EaseIn },
                });
                AnimationClip getUp = BuildClip(paths, new[]
                {
                    new Key { Time = 0f, Pose = sit },
                    new Key { Time = 0.55f, Pose = crouch, Ease = EaseInOut },
                    new Key { Time = 1.1f, Pose = stand, Ease = EaseInOut },
                });

                Save(fall, FallClipPath);
                Save(getUp, GetUpClipPath);
                AddStates();
                AssetDatabase.SaveAssets();
                Debug.Log("Teammate fall animations built.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(rig);
            }

            if (Application.isBatchMode)
                EditorApplication.Exit(0);
        }

        // Losing balance backwards: the body leans back, the arms fly forward.
        private static void Stagger(Dictionary<string, Transform> b)
        {
            Move(b["Hips"], new Vector3(0f, -0.08f, -0.08f));
            Aim(b["Hips"], new Vector3(0f, 0.96f, -0.28f));
            Aim(b["Spine"], new Vector3(0f, 0.93f, -0.36f));
            Aim(b["Chest"], new Vector3(0f, 0.92f, -0.4f));
            Aim(b["Neck"], new Vector3(0f, 1f, 0.1f));
            Aim(b["Head"], new Vector3(0f, 1f, 0.2f));
            Arms(b, new Vector3(0.45f, 0.1f, 0.9f), new Vector3(0.2f, 0.3f, 0.95f));
            Legs(b, new Vector3(0.1f, -1f, 0.15f), new Vector3(0.05f, -1f, -0.05f), new Vector3(0f, -0.3f, 1f));
        }

        // Sitting on the backside: legs stretched forward, body leaning back on the hands behind.
        private static void Sit(Dictionary<string, Transform> b)
        {
            Place(b["Hips"], new Vector3(0f, 0.09f, -0.22f));
            Aim(b["Hips"], new Vector3(0f, 0.9f, -0.44f));
            Aim(b["Spine"], new Vector3(0f, 0.92f, -0.4f));
            Aim(b["Chest"], new Vector3(0f, 0.95f, -0.3f));
            Aim(b["Neck"], new Vector3(0f, 1f, 0.15f));
            Aim(b["Head"], new Vector3(0f, 1f, 0.25f));
            Arms(b, new Vector3(0.3f, -0.75f, -0.6f), new Vector3(0.1f, -0.9f, -0.35f));
            Legs(b, new Vector3(0.22f, 0.02f, 1f), new Vector3(0.05f, -0.12f, 1f), new Vector3(0f, 0.85f, 0.5f));
        }

        // Halfway up: squatting with the feet under the body, leaning forward, hands on the knees.
        private static void Crouch(Dictionary<string, Transform> b)
        {
            Place(b["Hips"], new Vector3(0f, 0.5f, 0.02f));
            Aim(b["Hips"], new Vector3(0f, 0.9f, 0.44f));
            Aim(b["Spine"], new Vector3(0f, 0.85f, 0.52f));
            Aim(b["Chest"], new Vector3(0f, 0.9f, 0.44f));
            Aim(b["Neck"], new Vector3(0f, 1f, 0.2f));
            Aim(b["Head"], new Vector3(0f, 1f, 0.05f));
            Arms(b, new Vector3(0.2f, -0.55f, 0.8f), new Vector3(0.05f, -0.75f, 0.65f));
            Legs(b, new Vector3(0.18f, 0.08f, 1f), new Vector3(0.03f, -1f, -0.15f), new Vector3(0f, -0.25f, 1f));
        }

        // Directions are given for the left side (-X); the right side is mirrored.
        private static void Arms(Dictionary<string, Transform> b, Vector3 upper, Vector3 lower)
        {
            Aim(b["UpperArm.L"], new Vector3(-upper.x, upper.y, upper.z));
            Aim(b["LowerArm.L"], new Vector3(-lower.x, lower.y, lower.z));
            Aim(b["UpperArm.R"], upper);
            Aim(b["LowerArm.R"], lower);
        }

        private static void Legs(Dictionary<string, Transform> b, Vector3 upper, Vector3 lower, Vector3 foot)
        {
            Aim(b["UpperLeg.L"], new Vector3(-upper.x, upper.y, upper.z));
            Aim(b["LowerLeg.L"], new Vector3(-lower.x, lower.y, lower.z));
            Aim(b["Foot.L"], new Vector3(-foot.x, foot.y, foot.z));
            Aim(b["UpperLeg.R"], upper);
            Aim(b["LowerLeg.R"], lower);
            Aim(b["Foot.R"], foot);
        }

        /// <summary>Turns the bone so it points along <paramref name="direction"/> (model space), children follow.</summary>
        private static void Aim(Transform bone, Vector3 direction)
        {
            bone.rotation = Quaternion.FromToRotation(bone.up, direction.normalized) * bone.rotation;
        }

        private static void Move(Transform bone, Vector3 offset)
        {
            bone.position += offset;
        }

        private static void Place(Transform bone, Vector3 position)
        {
            bone.position = position;
        }

        private static Pose Capture(GameObject rig, AnimationClip idle, Dictionary<string, Transform> bones,
            Action<Dictionary<string, Transform>> shape)
        {
            rig.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            idle.SampleAnimation(rig, 0f);
            shape(bones);

            Pose pose = new Pose { HipsPosition = bones["Hips"].localPosition };
            foreach (KeyValuePair<string, Transform> bone in bones)
                pose.Rotations[bone.Key] = bone.Value.localRotation;
            return pose;
        }

        private static AnimationClip BuildClip(Dictionary<string, string> paths, Key[] keys)
        {
            float length = keys[keys.Length - 1].Time;
            int frames = Mathf.RoundToInt(length * FrameRate);
            Dictionary<string, AnimationCurve[]> rotations = paths.Keys.ToDictionary(name => name,
                _ => new[] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve(), new AnimationCurve() });
            AnimationCurve[] hips = { new AnimationCurve(), new AnimationCurve(), new AnimationCurve() };
            Dictionary<string, Quaternion> previous = new Dictionary<string, Quaternion>();

            for (int frame = 0; frame <= frames; frame++)
            {
                float time = frame / FrameRate;
                int segment = 1;
                while (segment < keys.Length - 1 && time > keys[segment].Time)
                    segment++;

                Key from = keys[segment - 1];
                Key to = keys[segment];
                float t = Mathf.Clamp01((time - from.Time) / (to.Time - from.Time));
                t = to.Ease != null ? to.Ease(t) : t;

                foreach (string name in paths.Keys)
                {
                    Quaternion q = Quaternion.Slerp(from.Pose.Rotations[name], to.Pose.Rotations[name], t);
                    // Keep the quaternion on one side, so per-component curves never flip through the long way.
                    if (previous.TryGetValue(name, out Quaternion last) && Quaternion.Dot(last, q) < 0f)
                        q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                    previous[name] = q;

                    AnimationCurve[] curves = rotations[name];
                    curves[0].AddKey(time, q.x);
                    curves[1].AddKey(time, q.y);
                    curves[2].AddKey(time, q.z);
                    curves[3].AddKey(time, q.w);
                }

                Vector3 position = Vector3.Lerp(from.Pose.HipsPosition, to.Pose.HipsPosition, t);
                hips[0].AddKey(time, position.x);
                hips[1].AddKey(time, position.y);
                hips[2].AddKey(time, position.z);
            }

            AnimationClip clip = new AnimationClip { frameRate = FrameRate };
            string[] components = { "x", "y", "z", "w" };
            foreach (string name in paths.Keys)
            {
                for (int i = 0; i < 4; i++)
                    clip.SetCurve(paths[name], typeof(Transform), "m_LocalRotation." + components[i], rotations[name][i]);
            }

            for (int i = 0; i < 3; i++)
                clip.SetCurve(paths["Hips"], typeof(Transform), "m_LocalPosition." + components[i], hips[i]);

            clip.EnsureQuaternionContinuity();
            return clip;
        }

        private static void Save(AnimationClip clip, string path)
        {
            AnimationClip existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(clip, path);
                return;
            }

            EditorUtility.CopySerialized(clip, existing);
            EditorUtility.SetDirty(existing);
        }

        private static void AddStates()
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            SetState(machine, FallState, AssetDatabase.LoadAssetAtPath<AnimationClip>(FallClipPath));
            SetState(machine, GetUpState, AssetDatabase.LoadAssetAtPath<AnimationClip>(GetUpClipPath));
            EditorUtility.SetDirty(controller);
        }

        private static void SetState(AnimatorStateMachine machine, string name, Motion motion)
        {
            AnimatorState state = machine.states.Select(child => child.state).FirstOrDefault(s => s.name == name)
                ?? machine.AddState(name);
            state.motion = motion;
            state.writeDefaultValues = true;
        }

        private static float EaseIn(float t) => t * t;
        private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);
        private static float EaseInOut(float t) => t * t * (3f - 2f * t);
    }
}
