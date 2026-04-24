using System;
using System.Collections.Generic;
using System.IO;
using Nebulamon.Combat;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Nebulamon.Editor
{
    public static class MonsterEightDirectionAnimatorBuilder
    {
        private const string DefaultPlayerClipsFolder = "Assets/Animations/Player Red Dragon Anim";
        private const string DefaultPlayerControllerPath = DefaultPlayerClipsFolder + "/_PlayerRedDragonAnim.controller";
        private const string SharedAttackClipsFolder = "Assets/Animations/Attacks Anim";
        private const string FireballProjectileControllerPath = SharedAttackClipsFolder + "/_FireballProjectile.controller";
        private const string PlaceholderSpritePath = "Assets/Art/PlaceholderSquare.png";
        private const float ScaffoldClipDuration = 0.25f;
        private const float ScaffoldClipSampleRate = 12f;

        private readonly struct DirectionInfo
        {
            public DirectionInfo(string suffix, Vector2 position)
            {
                Suffix = suffix;
                Position = position;
            }

            public string Suffix { get; }
            public Vector2 Position { get; }
        }

        private static readonly DirectionInfo[] Directions =
        {
            new("Down", new Vector2(0f, -1f)),
            new("LowerLeft", new Vector2(-0.7071f, -0.7071f)),
            new("Left", new Vector2(-1f, 0f)),
            new("UpperLeft", new Vector2(-0.7071f, 0.7071f)),
            new("Up", new Vector2(0f, 1f)),
            new("UpperRight", new Vector2(0.7071f, 0.7071f)),
            new("Right", new Vector2(1f, 0f)),
            new("LowerRight", new Vector2(0.7071f, -0.7071f)),
        };

        [InitializeOnLoadMethod]
        private static void RegisterAttackClipBootstrap()
        {
            EditorApplication.delayCall -= TryBootstrapAttackClips;
            EditorApplication.delayCall += TryBootstrapAttackClips;
        }

        [MenuItem("Nebulamon/Animation/Rebuild Selected 8-Dir Controller")]
        private static void RebuildSelectedController()
        {
            EnsureDefaultAttackClips(logResult: false);

            UnityEngine.Object selected = Selection.activeObject;
            if (selected == null)
            {
                Debug.LogWarning("Select an Animator Controller, animation clip, or animation folder first.");
                return;
            }

            string selectedPath = AssetDatabase.GetAssetPath(selected);
            if (string.IsNullOrWhiteSpace(selectedPath))
            {
                Debug.LogWarning("Unable to resolve the selected asset path.");
                return;
            }

            string folderPath = ResolveFolderPath(selectedPath);
            string controllerPath = ResolveControllerPath(selectedPath, folderPath);
            RebuildController(controllerPath, folderPath);
        }

        [MenuItem("Nebulamon/Animation/Rebuild Player Red Dragon Controller")]
        private static void RebuildPlayerRedDragonController()
        {
            EnsureDefaultAttackClips(logResult: false);
            RebuildController(DefaultPlayerControllerPath, DefaultPlayerClipsFolder);
            RebuildFireballProjectileController();
        }

        [MenuItem("Nebulamon/Animation/Scaffold Shared Attack Clips")]
        private static void ScaffoldSharedAttackClips()
        {
            bool createdAny = EnsureDefaultAttackClips(logResult: true);
            if (!AssetDatabase.IsValidFolder(DefaultPlayerClipsFolder))
            {
                return;
            }

            RebuildController(DefaultPlayerControllerPath, DefaultPlayerClipsFolder);
            RebuildFireballProjectileController();
            if (!createdAny)
            {
                Debug.Log("Directional attack clips already existed. Rebuilt the Player Red Dragon controller so it stays in sync.");
            }
        }

        private static void RebuildController(string controllerPath, string clipsFolderPath)
        {
            if (!AssetDatabase.IsValidFolder(clipsFolderPath))
            {
                Debug.LogWarning($"Animation folder was not found: {clipsFolderPath}");
                return;
            }

            List<AnimationClip> clips = LoadAnimationClips(GetClipFoldersForController(controllerPath, clipsFolderPath));
            if (clips.Count == 0)
            {
                Debug.LogWarning($"No animation clips were found under {clipsFolderPath}");
                return;
            }

            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            }

            ClearController(controllerPath, controller);
            ConfigureController(controller, clips);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(controllerPath, ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.Refresh();

            Debug.Log($"Rebuilt 8-direction animator controller at {controllerPath}");
        }

        private static void TryBootstrapAttackClips()
        {
            EditorApplication.delayCall -= TryBootstrapAttackClips;

            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            EnsureDefaultAttackClips(logResult: false);

            if (!AssetDatabase.IsValidFolder(DefaultPlayerClipsFolder))
            {
                return;
            }

            RebuildController(DefaultPlayerControllerPath, DefaultPlayerClipsFolder);
            RebuildFireballProjectileController();
        }

        private static bool EnsureDefaultAttackClips(bool logResult)
        {
            if (!AssetDatabase.IsValidFolder(DefaultPlayerClipsFolder) || !AssetDatabase.IsValidFolder(SharedAttackClipsFolder))
            {
                return false;
            }

            Dictionary<string, AnimationClip> idleClips = FindDirectionalClips(LoadAnimationClips(DefaultPlayerClipsFolder), "Idle");
            Sprite fallbackSprite = ResolveFallbackScaffoldSprite();
            bool createdAny = false;

            for (int index = 0; index < Directions.Length; index++)
            {
                DirectionInfo direction = Directions[index];
                Sprite directionSprite = ResolveDirectionalScaffoldSprite(idleClips, direction.Suffix) ?? fallbackSprite;

                createdAny |= EnsureSingleSpriteClip(
                    $"{SharedAttackClipsFolder}/BasicAttack_{direction.Suffix}.anim",
                    $"BasicAttack_{direction.Suffix}",
                    directionSprite);

                createdAny |= EnsureSingleSpriteClip(
                    $"{SharedAttackClipsFolder}/Fireball_{direction.Suffix}.anim",
                    $"Fireball_{direction.Suffix}",
                    directionSprite);
            }

            if (!createdAny)
            {
                if (logResult)
                {
                    Debug.Log("Directional attack clips already exist under Assets/Animations/Attacks Anim.");
                }

                return false;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (logResult)
            {
                Debug.Log("Created directional BasicAttack_* and Fireball_* clips under Assets/Animations/Attacks Anim.");
            }

            return true;
        }

        private static void RebuildFireballProjectileController()
        {
            if (!AssetDatabase.IsValidFolder(SharedAttackClipsFolder))
            {
                return;
            }

            List<AnimationClip> clips = LoadAnimationClips(SharedAttackClipsFolder);
            Dictionary<string, AnimationClip> fireballClips = FindDirectionalClips(clips, "Fireball", "ProjectileFireball", "Projectile", "RangedAttack", "Ranged", "Cast");
            if (fireballClips.Count != Directions.Length)
            {
                Debug.LogWarning("Fireball projectile controller was not rebuilt because all 8 directional fireball clips were not found.");
                return;
            }

            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(FireballProjectileControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(FireballProjectileControllerPath);
            }

            ClearController(FireballProjectileControllerPath, controller);
            ClearParametersAndLayers(controller);

            AddParameter(controller, "LookX", AnimatorControllerParameterType.Float);
            AddParameter(controller, "LookY", AnimatorControllerParameterType.Float);

            var stateMachine = new AnimatorStateMachine { name = "Base Layer" };
            AssetDatabase.AddObjectToAsset(stateMachine, controller);

            AnimatorControllerLayer baseLayer = new AnimatorControllerLayer
            {
                name = "Base Layer",
                defaultWeight = 1f,
                stateMachine = stateMachine
            };

            controller.layers = new[] { baseLayer };

            AnimatorState projectileState = stateMachine.AddState("Projectile", new Vector3(240f, 120f, 0f));
            projectileState.motion = CreateDirectionalBlendTree(controller, "ProjectileFireball8Dir", "LookX", "LookY", fireballClips);
            stateMachine.defaultState = projectileState;

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(FireballProjectileControllerPath, ImportAssetOptions.ForceSynchronousImport);
        }

        private static void ConfigureController(AnimatorController controller, List<AnimationClip> clips)
        {
            ClearParametersAndLayers(controller);

            AddParameter(controller, "MoveX", AnimatorControllerParameterType.Float);
            AddParameter(controller, "MoveY", AnimatorControllerParameterType.Float);
            AddParameter(controller, "LookX", AnimatorControllerParameterType.Float);
            AddParameter(controller, "LookY", AnimatorControllerParameterType.Float);
            AddParameter(controller, "Speed", AnimatorControllerParameterType.Float);
            AddParameter(controller, "IsMoving", AnimatorControllerParameterType.Bool);
            AddParameter(controller, "IsAttacking", AnimatorControllerParameterType.Bool);
            AddParameter(controller, "AttackType", AnimatorControllerParameterType.Int);
            AddParameter(controller, "HealthRatio", AnimatorControllerParameterType.Float);
            AddParameter(controller, "EnergyRatio", AnimatorControllerParameterType.Float);
            AddParameter(controller, "IsDefeated", AnimatorControllerParameterType.Bool);

            var stateMachine = new AnimatorStateMachine { name = "Base Layer" };
            AssetDatabase.AddObjectToAsset(stateMachine, controller);

            AnimatorControllerLayer baseLayer = new AnimatorControllerLayer
            {
                name = "Base Layer",
                defaultWeight = 1f,
                stateMachine = stateMachine
            };

            controller.layers = new[] { baseLayer };

            Dictionary<string, AnimationClip> idleClips = FindDirectionalClips(clips, "Idle");
            Dictionary<string, AnimationClip> moveClips = FindDirectionalClips(clips, "Move");
            Dictionary<string, AnimationClip> basicAttackClips = FindDirectionalClips(clips, "BasicAttack", "Attack", "Melee", "DashMelee", "DashAttack");
            Dictionary<string, AnimationClip> fireballClips = FindDirectionalClips(clips, "Fireball", "RangedAttack", "Ranged", "Cast", "Projectile");
            AnimationClip defeatedClip = FindSingleClip(clips, "Defeated", "Defeat", "Death", "Dead", "KO");

            if (idleClips.Count != Directions.Length)
            {
                throw new InvalidOperationException("The controller builder requires all 8 idle clips.");
            }

            if (moveClips.Count != Directions.Length)
            {
                throw new InvalidOperationException("The controller builder requires all 8 move clips.");
            }

            bool usingIdleFallbackForBasicAttack = basicAttackClips.Count == 0;
            bool usingIdleFallbackForFireball = fireballClips.Count == 0;
            bool usingIdleFallbackForDefeat = defeatedClip == null;

            if (usingIdleFallbackForBasicAttack)
            {
                basicAttackClips = idleClips;
            }

            if (usingIdleFallbackForFireball)
            {
                fireballClips = idleClips;
            }

            if (usingIdleFallbackForDefeat)
            {
                defeatedClip = idleClips["Down"];
            }

            AnimatorState idleState = stateMachine.AddState("Idle", new Vector3(220f, 120f, 0f));
            idleState.motion = CreateDirectionalBlendTree(controller, "Idle8Dir", "LookX", "LookY", idleClips);

            AnimatorState moveState = stateMachine.AddState("Move", new Vector3(420f, 120f, 0f));
            moveState.motion = CreateDirectionalBlendTree(controller, "Move8Dir", "MoveX", "MoveY", moveClips);

            AnimatorState basicAttackState = stateMachine.AddState("BasicAttack", new Vector3(420f, -40f, 0f));
            basicAttackState.motion = CreateDirectionalBlendTree(controller, "BasicAttack8Dir", "LookX", "LookY", basicAttackClips);

            AnimatorState fireballAttackState = stateMachine.AddState("FireballAttack", new Vector3(420f, -180f, 0f));
            fireballAttackState.motion = CreateDirectionalBlendTree(controller, "FireballAttack8Dir", "LookX", "LookY", fireballClips);

            AnimatorState defeatedState = stateMachine.AddState("Defeated", new Vector3(620f, -320f, 0f));
            defeatedState.motion = defeatedClip;

            stateMachine.defaultState = idleState;

            AddTransition(idleState, moveState, hasExitTime: false, duration: 0.03f, transition =>
            {
                transition.AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");
            });

            AddTransition(moveState, idleState, hasExitTime: false, duration: 0.03f, transition =>
            {
                transition.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMoving");
            });

            AddAnyStateTransition(stateMachine, basicAttackState, duration: 0.02f, transition =>
            {
                transition.AddCondition(AnimatorConditionMode.If, 0f, "IsAttacking");
                transition.AddCondition(AnimatorConditionMode.Equals, (float)CombatActionType.BasicAttack, "AttackType");
                transition.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDefeated");
            });

            AddAnyStateTransition(stateMachine, fireballAttackState, duration: 0.02f, transition =>
            {
                transition.AddCondition(AnimatorConditionMode.If, 0f, "IsAttacking");
                transition.AddCondition(AnimatorConditionMode.Equals, (float)CombatActionType.Fireball, "AttackType");
                transition.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDefeated");
            });

            AddAnyStateTransition(stateMachine, defeatedState, duration: 0f, transition =>
            {
                transition.AddCondition(AnimatorConditionMode.If, 0f, "IsDefeated");
            });

            AddTransition(basicAttackState, moveState, hasExitTime: false, duration: 0.02f, transition =>
            {
                transition.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsAttacking");
                transition.AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");
            });

            AddTransition(basicAttackState, idleState, hasExitTime: false, duration: 0.02f, transition =>
            {
                transition.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsAttacking");
                transition.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMoving");
            });

            AddTransition(fireballAttackState, moveState, hasExitTime: false, duration: 0.02f, transition =>
            {
                transition.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsAttacking");
                transition.AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");
            });

            AddTransition(fireballAttackState, idleState, hasExitTime: false, duration: 0.02f, transition =>
            {
                transition.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsAttacking");
                transition.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMoving");
            });

            if (usingIdleFallbackForBasicAttack)
            {
                Debug.LogWarning("No directional basic attack clips were found. Using idle clips as temporary placeholders.");
            }

            if (usingIdleFallbackForFireball)
            {
                Debug.LogWarning("No directional fireball clips were found. Using idle clips as temporary placeholders.");
            }

            if (usingIdleFallbackForDefeat)
            {
                Debug.LogWarning("No defeat clip was found. Using Idle_Down as a temporary placeholder.");
            }
        }

        private static void ClearController(string controllerPath, AnimatorController controller)
        {
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(controllerPath))
            {
                if (asset == null || asset == controller)
                {
                    continue;
                }

                UnityEngine.Object.DestroyImmediate(asset, true);
            }
        }

        private static BlendTree CreateDirectionalBlendTree(
            AnimatorController controller,
            string name,
            string parameterX,
            string parameterY,
            IReadOnlyDictionary<string, AnimationClip> clips)
        {
            var blendTree = new BlendTree
            {
                name = name,
                blendType = BlendTreeType.SimpleDirectional2D,
                blendParameter = parameterX,
                blendParameterY = parameterY,
                useAutomaticThresholds = false
            };

            AssetDatabase.AddObjectToAsset(blendTree, controller);

            for (int index = 0; index < Directions.Length; index++)
            {
                DirectionInfo direction = Directions[index];
                blendTree.AddChild(clips[direction.Suffix], direction.Position);
            }

            return blendTree;
        }

        private static Dictionary<string, AnimationClip> FindDirectionalClips(IEnumerable<AnimationClip> clips, params string[] prefixes)
        {
            var result = new Dictionary<string, AnimationClip>(StringComparer.OrdinalIgnoreCase);

            foreach (AnimationClip clip in clips)
            {
                string normalizedName = NormalizeName(clip.name);
                for (int prefixIndex = 0; prefixIndex < prefixes.Length; prefixIndex++)
                {
                    string normalizedPrefix = NormalizeName(prefixes[prefixIndex]);
                    for (int directionIndex = 0; directionIndex < Directions.Length; directionIndex++)
                    {
                        string direction = Directions[directionIndex].Suffix;
                        if (normalizedName != normalizedPrefix + NormalizeName(direction))
                        {
                            continue;
                        }

                        if (!result.ContainsKey(direction))
                        {
                            result.Add(direction, clip);
                        }
                    }
                }
            }

            return result;
        }

        private static AnimationClip FindSingleClip(IEnumerable<AnimationClip> clips, params string[] names)
        {
            foreach (AnimationClip clip in clips)
            {
                string normalizedName = NormalizeName(clip.name);
                for (int index = 0; index < names.Length; index++)
                {
                    if (normalizedName == NormalizeName(names[index]))
                    {
                        return clip;
                    }
                }
            }

            return null;
        }

        private static List<string> GetClipFoldersForController(string controllerPath, string clipsFolderPath)
        {
            var folders = new List<string> { clipsFolderPath };
            if ((string.Equals(controllerPath, DefaultPlayerControllerPath, StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(clipsFolderPath, DefaultPlayerClipsFolder, StringComparison.OrdinalIgnoreCase)) &&
                AssetDatabase.IsValidFolder(SharedAttackClipsFolder))
            {
                folders.Add(SharedAttackClipsFolder);
            }

            return folders;
        }

        private static List<AnimationClip> LoadAnimationClips(params string[] folderPaths)
        {
            return LoadAnimationClips((IEnumerable<string>)folderPaths);
        }

        private static List<AnimationClip> LoadAnimationClips(IEnumerable<string> folderPaths)
        {
            var clips = new List<AnimationClip>();
            var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (string folderPath in folderPaths)
            {
                if (string.IsNullOrWhiteSpace(folderPath) || !AssetDatabase.IsValidFolder(folderPath))
                {
                    continue;
                }

                string[] guids = AssetDatabase.FindAssets("t:AnimationClip", new[] { folderPath });
                for (int index = 0; index < guids.Length; index++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guids[index]);
                    if (!seenPaths.Add(path))
                    {
                        continue;
                    }

                    AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                    if (clip != null)
                    {
                        clips.Add(clip);
                    }
                }
            }

            return clips;
        }

        private static bool EnsureSingleSpriteClip(string clipPath, string clipName, Sprite sprite)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath) != null)
            {
                return false;
            }

            var clip = new AnimationClip
            {
                name = clipName,
                frameRate = ScaffoldClipSampleRate,
                wrapMode = WrapMode.Once
            };

            if (sprite != null)
            {
                EditorCurveBinding binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
                ObjectReferenceKeyframe[] keyframes =
                {
                    new ObjectReferenceKeyframe { time = 0f, value = sprite },
                    new ObjectReferenceKeyframe { time = ScaffoldClipDuration, value = sprite }
                };
                AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);
            }

            AssetDatabase.CreateAsset(clip, clipPath);
            return true;
        }

        private static Sprite ResolveDirectionalScaffoldSprite(
            IReadOnlyDictionary<string, AnimationClip> idleClips,
            string directionSuffix)
        {
            if (idleClips == null || !idleClips.TryGetValue(directionSuffix, out AnimationClip clip) || clip == null)
            {
                return null;
            }

            return ExtractFirstSprite(clip);
        }

        private static Sprite ResolveFallbackScaffoldSprite()
        {
            Dictionary<string, AnimationClip> idleClips = FindDirectionalClips(LoadAnimationClips(DefaultPlayerClipsFolder), "Idle");
            for (int index = 0; index < Directions.Length; index++)
            {
                Sprite sprite = ResolveDirectionalScaffoldSprite(idleClips, Directions[index].Suffix);
                if (sprite != null)
                {
                    return sprite;
                }
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderSpritePath);
        }

        private static Sprite ExtractFirstSprite(AnimationClip clip)
        {
            if (clip == null)
            {
                return null;
            }

            EditorCurveBinding[] bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
            for (int bindingIndex = 0; bindingIndex < bindings.Length; bindingIndex++)
            {
                EditorCurveBinding binding = bindings[bindingIndex];
                if (binding.type != typeof(SpriteRenderer) || binding.propertyName != "m_Sprite")
                {
                    continue;
                }

                ObjectReferenceKeyframe[] keyframes = AnimationUtility.GetObjectReferenceCurve(clip, binding);
                for (int keyframeIndex = 0; keyframeIndex < keyframes.Length; keyframeIndex++)
                {
                    if (keyframes[keyframeIndex].value is Sprite sprite)
                    {
                        return sprite;
                    }
                }
            }

            return null;
        }

        private static void AddParameter(AnimatorController controller, string name, AnimatorControllerParameterType type)
        {
            controller.AddParameter(name, type);
        }

        private static void ClearParametersAndLayers(AnimatorController controller)
        {
            for (int index = controller.parameters.Length - 1; index >= 0; index--)
            {
                controller.RemoveParameter(index);
            }

            for (int index = controller.layers.Length - 1; index >= 0; index--)
            {
                controller.RemoveLayer(index);
            }
        }

        private static void AddTransition(
            AnimatorState fromState,
            AnimatorState toState,
            bool hasExitTime,
            float duration,
            Action<AnimatorStateTransition> configure)
        {
            AnimatorStateTransition transition = fromState.AddTransition(toState);
            transition.hasExitTime = hasExitTime;
            transition.hasFixedDuration = true;
            transition.duration = duration;
            transition.exitTime = 0f;
            transition.canTransitionToSelf = false;
            configure?.Invoke(transition);
        }

        private static void AddAnyStateTransition(
            AnimatorStateMachine stateMachine,
            AnimatorState targetState,
            float duration,
            Action<AnimatorStateTransition> configure)
        {
            AnimatorStateTransition transition = stateMachine.AddAnyStateTransition(targetState);
            transition.hasExitTime = false;
            transition.hasFixedDuration = true;
            transition.duration = duration;
            transition.exitTime = 0f;
            transition.canTransitionToSelf = false;
            configure?.Invoke(transition);
        }

        private static string ResolveFolderPath(string selectedPath)
        {
            if (AssetDatabase.IsValidFolder(selectedPath))
            {
                return selectedPath;
            }

            string directory = Path.GetDirectoryName(selectedPath);
            return string.IsNullOrWhiteSpace(directory) ? "Assets" : directory.Replace("\\", "/");
        }

        private static string ResolveControllerPath(string selectedPath, string folderPath)
        {
            if (selectedPath.EndsWith(".controller", StringComparison.OrdinalIgnoreCase))
            {
                return selectedPath;
            }

            string[] controllerGuids = AssetDatabase.FindAssets("t:AnimatorController", new[] { folderPath });
            if (controllerGuids.Length > 0)
            {
                return AssetDatabase.GUIDToAssetPath(controllerGuids[0]);
            }

            string folderName = Path.GetFileName(folderPath.TrimEnd('/'));
            return $"{folderPath}/_{folderName.Replace(" ", string.Empty)}.controller";
        }

        private static string NormalizeName(string value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? string.Empty
                : value.Replace("_", string.Empty)
                    .Replace(" ", string.Empty)
                    .Replace("-", string.Empty)
                    .ToLowerInvariant();
        }
    }
}
