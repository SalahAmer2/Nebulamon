using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Nebulamon.Editor
{
    public static class FireballAttackClipRepair
    {
        private const string AttackArtFolder = "Assets/Art/Attacks";
        private const string AttackClipFolder = "Assets/Animations/Attacks Anim";

        private static readonly string[] DirectionSuffixes =
        {
            "Down",
            "Left",
            "LowerLeft",
            "LowerRight",
            "Right",
            "Up",
            "UpperLeft",
            "UpperRight"
        };

        [InitializeOnLoadMethod]
        private static void RegisterAutoRepair()
        {
            EditorApplication.delayCall -= TryAutoRepair;
            EditorApplication.delayCall += TryAutoRepair;
        }

        [MenuItem("Nebulamon/Animation/Fix Fireball Clip Sprite Imports")]
        private static void RepairFromMenu()
        {
            RepairFireballImportsAndClips(logResult: true);
        }

        private static void TryAutoRepair()
        {
            EditorApplication.delayCall -= TryAutoRepair;

            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            RepairFireballImportsAndClips(logResult: false);
        }

        private static void RepairFireballImportsAndClips(bool logResult)
        {
            if (!AssetDatabase.IsValidFolder(AttackArtFolder) || !AssetDatabase.IsValidFolder(AttackClipFolder))
            {
                return;
            }

            Dictionary<string, string> artPathsByDirection = BuildFireballArtPathMap();
            bool changedAny = false;

            for (int index = 0; index < DirectionSuffixes.Length; index++)
            {
                string direction = DirectionSuffixes[index];
                if (!artPathsByDirection.TryGetValue(direction, out string artPath))
                {
                    continue;
                }

                string clipPath = $"{AttackClipFolder}/Fireball_{direction}.anim";
                if (!ShouldRepairClip(clipPath))
                {
                    continue;
                }

                changedAny |= NormalizeTextureImport(artPath);
                changedAny |= RebindFireballClip(clipPath, artPath);
            }

            if (!changedAny)
            {
                if (logResult)
                {
                    Debug.Log("Fireball clip sprite imports already looked correct.");
                }

                return;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (logResult)
            {
                Debug.Log("Fixed fireball attack sprite imports and rebound Fireball_* clips to centered full-image sprites.");
            }
        }

        private static Dictionary<string, string> BuildFireballArtPathMap()
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string[] textureGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { AttackArtFolder });
            for (int index = 0; index < textureGuids.Length; index++)
            {
                string path = AssetDatabase.GUIDToAssetPath(textureGuids[index]);
                string fileName = Path.GetFileNameWithoutExtension(path);
                string normalized = NormalizeName(fileName);

                for (int directionIndex = 0; directionIndex < DirectionSuffixes.Length; directionIndex++)
                {
                    string direction = DirectionSuffixes[directionIndex];
                    if (normalized != NormalizeName("fireball " + direction))
                    {
                        continue;
                    }

                    result[direction] = path;
                    break;
                }
            }

            return result;
        }

        private static bool NormalizeTextureImport(string texturePath)
        {
            var importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
            if (importer == null)
            {
                return false;
            }

            bool changed = false;

            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }

            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }

            if (importer.filterMode != FilterMode.Point)
            {
                importer.filterMode = FilterMode.Point;
                changed = true;
            }

            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                changed = true;
            }

            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                changed = true;
            }

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (settings.spriteMeshType != SpriteMeshType.FullRect)
            {
                settings.spriteMeshType = SpriteMeshType.FullRect;
                changed = true;
            }

            if (settings.spriteAlignment != (int)SpriteAlignment.Center)
            {
                settings.spriteAlignment = (int)SpriteAlignment.Center;
                changed = true;
            }

            if ((settings.spritePivot - new Vector2(0.5f, 0.5f)).sqrMagnitude > 0.0001f)
            {
                settings.spritePivot = new Vector2(0.5f, 0.5f);
                changed = true;
            }

            if (changed)
            {
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }

            return changed;
        }

        private static bool RebindFireballClip(string clipPath, string texturePath)
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null)
            {
                return false;
            }

            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(texturePath);
            if (sprite == null)
            {
                return false;
            }

            EditorCurveBinding binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
            ObjectReferenceKeyframe[] currentFrames = AnimationUtility.GetObjectReferenceCurve(clip, binding);
            if (currentFrames != null &&
                currentFrames.Length == 1 &&
                currentFrames[0].value == sprite)
            {
                return false;
            }

            ObjectReferenceKeyframe[] keyframes =
            {
                new ObjectReferenceKeyframe { time = 0f, value = sprite }
            };
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);
            EditorUtility.SetDirty(clip);
            return true;
        }

        private static bool ShouldRepairClip(string clipPath)
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null)
            {
                return false;
            }

            EditorCurveBinding binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
            ObjectReferenceKeyframe[] currentFrames = AnimationUtility.GetObjectReferenceCurve(clip, binding);
            return currentFrames == null || currentFrames.Length <= 1;
        }

        private static string NormalizeName(string value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? string.Empty
                : value.Replace(" ", string.Empty)
                    .Replace("_", string.Empty)
                    .Replace("-", string.Empty)
                    .ToLowerInvariant();
        }
    }
}
