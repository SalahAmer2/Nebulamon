#if UNITY_EDITOR
using System.IO;
using Nebulamon.AI;
using Nebulamon.Combat;
using Nebulamon.Core;
using Nebulamon.Data;
using Nebulamon.Player;
using Nebulamon.UI;
using Nebulamon.Visuals;
using Nebulamon.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System;

namespace Nebulamon.EditorTools
{
    [InitializeOnLoad]
    public static class NebulamonStarterSceneBootstrap
    {
        private const string ScenesFolder = "Assets/Scenes";
        private const string ArtFolder = "Assets/Art";
        private const string DataFolder = "Assets/Data/Monsters";
        private const string ScenePath = ScenesFolder + "/CombatTestScene.unity";
        private const string PlaceholderSpritePath = ArtFolder + "/PlaceholderSquare.png";
        private const string PlayerOneDefinitionPath = DataFolder + "/StarterAzure.asset";
        private const string PlayerTwoDefinitionPath = DataFolder + "/StarterVerdant.asset";
        private const string EnemyDefinitionPath = DataFolder + "/TrainingShade.asset";
        private const string FireballProjectileControllerPath = "Assets/Animations/Attacks Anim/_FireballProjectile.controller";

        static NebulamonStarterSceneBootstrap()
        {
            EditorApplication.delayCall += TryGenerateStarterContent;
        }

        private static void TryGenerateStarterContent()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(ToAbsoluteProjectPath(ScenePath)))
            {
                return;
            }

            Scene activeScene = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(activeScene.path))
            {
                Debug.Log("Nebulamon starter scene generation is waiting because the current scene is still untitled. Use Nebulamon/Open Combat Test Scene after saving or discarding the default scene.");
                return;
            }

            GenerateStarterContent(openGeneratedScene: false);
        }

        private static void GenerateStarterContent(bool openGeneratedScene)
        {
            EnsureFolder(ScenesFolder);
            EnsureFolder(ArtFolder);
            EnsureFolder(DataFolder);

            EnsureStarterAssets(
                out Sprite placeholderSprite,
                out MonsterDefinition playerOne,
                out MonsterDefinition playerTwo,
                out MonsterDefinition enemyDefinition);

            CreateCombatTestScene(placeholderSprite, playerOne, playerTwo, enemyDefinition);
            AddSceneToBuildSettings(ScenePath);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (SceneView.lastActiveSceneView != null)
            {
                SceneView.lastActiveSceneView.in2DMode = true;
                SceneView.lastActiveSceneView.orthographic = true;
            }

            if (openGeneratedScene)
            {
                Scene openedScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                SyncCombatTestScene(openedScene, placeholderSprite);
            }

            UnityEngine.Object sceneAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(ScenePath);
            EditorGUIUtility.PingObject(sceneAsset);
            Debug.Log("Nebulamon starter 2D scene generated at Assets/Scenes/CombatTestScene.unity");
        }

        [MenuItem("Nebulamon/Open Combat Test Scene")]
        private static void OpenCombatTestScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            if (!File.Exists(ToAbsoluteProjectPath(ScenePath)))
            {
                GenerateStarterContent(openGeneratedScene: true);
                return;
            }

            EnsureStarterAssets(
                out Sprite placeholderSprite,
                out _,
                out _,
                out _);
            AssetDatabase.SaveAssets();

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            SyncCombatTestScene(scene, placeholderSprite);
        }

        [MenuItem("Nebulamon/Sync Combat Test Scene")]
        private static void SyncCombatTestSceneMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            if (!File.Exists(ToAbsoluteProjectPath(ScenePath)))
            {
                GenerateStarterContent(openGeneratedScene: true);
                return;
            }

            EnsureStarterAssets(
                out Sprite placeholderSprite,
                out _,
                out _,
                out _);
            AssetDatabase.SaveAssets();

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            SyncCombatTestScene(scene, placeholderSprite);
        }

        private static void EnsureStarterAssets(
            out Sprite placeholderSprite,
            out MonsterDefinition playerOne,
            out MonsterDefinition playerTwo,
            out MonsterDefinition enemyDefinition)
        {
            placeholderSprite = EnsurePlaceholderSprite();
            playerOne = EnsureMonsterDefinition(
                PlayerOneDefinitionPath,
                "Starter Azure",
                120,
                110f,
                21f,
                4.4f,
                15,
                1.2f,
                0.08f,
                0.6f,
                55f,
                28,
                7.5f,
                11.2f,
                0.14f,
                0f,
                65f,
                new Color(0.33f, 0.75f, 1f, 1f),
                placeholderSprite);
            playerTwo = EnsureMonsterDefinition(
                PlayerTwoDefinitionPath,
                "Starter Verdant",
                95,
                100f,
                23f,
                5.1f,
                11,
                1.35f,
                0.05f,
                0.45f,
                50f,
                23,
                7.8f,
                10.7f,
                0.1f,
                0f,
                60f,
                new Color(0.38f, 1f, 0.55f, 1f),
                placeholderSprite);
            enemyDefinition = EnsureMonsterDefinition(
                EnemyDefinitionPath,
                "Training Shade",
                90,
                95f,
                17f,
                3.8f,
                9,
                1.1f,
                0.1f,
                0.65f,
                48f,
                22,
                7.2f,
                11.4f,
                0.18f,
                0f,
                56f,
                new Color(1f, 0.48f, 0.22f, 1f),
                placeholderSprite);
        }

        private static Sprite EnsurePlaceholderSprite()
        {
            string absolutePath = ToAbsoluteProjectPath(PlaceholderSpritePath);
            if (!File.Exists(absolutePath))
            {
                var texture = new Texture2D(16, 16, TextureFormat.RGBA32, false);
                for (int y = 0; y < texture.height; y++)
                {
                    for (int x = 0; x < texture.width; x++)
                    {
                        texture.SetPixel(x, y, Color.white);
                    }
                }

                texture.Apply();
                File.WriteAllBytes(absolutePath, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
            }

            AssetDatabase.ImportAsset(PlaceholderSpritePath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(PlaceholderSpritePath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.spritePixelsPerUnit = 16f;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderSpritePath);
        }

        private static MonsterDefinition EnsureMonsterDefinition(
            string assetPath,
            string monsterName,
            int maxHealth,
            float maxEnergy,
            float energyRegenPerSecond,
            float moveSpeed,
            int basicDamage,
            float basicRange,
            float basicWindup,
            float basicCooldown,
            float basicEnergyCost,
            int fireballDamage,
            float fireballRange,
            float fireballProjectileSpeed,
            float fireballWindup,
            float fireballCooldown,
            float fireballEnergyCost,
            Color fireballColor,
            Sprite sprite)
        {
            MonsterDefinition asset = AssetDatabase.LoadAssetAtPath<MonsterDefinition>(assetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<MonsterDefinition>();
                AssetDatabase.CreateAsset(asset, assetPath);
            }

            var serializedObject = new SerializedObject(asset);
            serializedObject.FindProperty("monsterName").stringValue = monsterName;
            serializedObject.FindProperty("maxHealth").intValue = maxHealth;
            serializedObject.FindProperty("maxEnergy").floatValue = maxEnergy;
            serializedObject.FindProperty("energyRegenPerSecond").floatValue = energyRegenPerSecond;
            serializedObject.FindProperty("moveSpeed").floatValue = moveSpeed;

            SerializedProperty basicAttack = serializedObject.FindProperty("basicAttack");
            basicAttack.FindPropertyRelative("damage").intValue = basicDamage;
            basicAttack.FindPropertyRelative("range").floatValue = basicRange;
            basicAttack.FindPropertyRelative("windup").floatValue = basicWindup;
            basicAttack.FindPropertyRelative("cooldown").floatValue = basicCooldown;
            basicAttack.FindPropertyRelative("energyCost").floatValue = basicEnergyCost;

            SerializedProperty fireballAttack = serializedObject.FindProperty("fireballAttack");
            fireballAttack.FindPropertyRelative("damage").intValue = fireballDamage;
            fireballAttack.FindPropertyRelative("range").floatValue = fireballRange;
            fireballAttack.FindPropertyRelative("projectileSpeed").floatValue = fireballProjectileSpeed;
            fireballAttack.FindPropertyRelative("windup").floatValue = fireballWindup;
            fireballAttack.FindPropertyRelative("cooldown").floatValue = fireballCooldown;
            fireballAttack.FindPropertyRelative("energyCost").floatValue = fireballEnergyCost;
            RuntimeAnimatorController projectileAnimatorController =
                AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(FireballProjectileControllerPath);
            if (projectileAnimatorController != null)
            {
                fireballAttack.FindPropertyRelative("projectileAnimatorController").objectReferenceValue = projectileAnimatorController;
            }
            fireballAttack.FindPropertyRelative("projectileRadius").floatValue = 0.18f;
            fireballAttack.FindPropertyRelative("projectileScale").floatValue = 0.42f;
            fireballAttack.FindPropertyRelative("projectileColor").colorValue = fireballColor;
            fireballAttack.FindPropertyRelative("impactKnockbackDistance").floatValue = 0.3f;
            fireballAttack.FindPropertyRelative("impactKnockbackDuration").floatValue = 0.26f;

            serializedObject.FindProperty("abilities").arraySize = 0;
            SerializedProperty overworldSprite = serializedObject.FindProperty("overworldSprite");
            SerializedProperty portraitSprite = serializedObject.FindProperty("portraitSprite");
            if (overworldSprite.objectReferenceValue == null)
            {
                overworldSprite.objectReferenceValue = sprite;
            }

            if (portraitSprite.objectReferenceValue == null)
            {
                portraitSprite.objectReferenceValue = overworldSprite.objectReferenceValue != null
                    ? overworldSprite.objectReferenceValue
                    : sprite;
            }
            serializedObject.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static void CreateCombatTestScene(
            Sprite placeholderSprite,
            MonsterDefinition playerOne,
            MonsterDefinition playerTwo,
            MonsterDefinition enemyDefinition)
        {
            SceneSetup[] previousSetup = EditorSceneManager.GetSceneManagerSetup();
            Scene scene = default;

            try
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SetActiveScene(scene);

                GameObject cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                cameraObject.transform.position = new Vector3(0f, 0f, -10f);
                Camera camera = cameraObject.AddComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = 6f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.11f, 0.15f, 0.22f, 1f);

                CreateSpriteObject("ArenaFloor", placeholderSprite, new Vector3(0f, 0f, 0f), new Vector3(14f, 9f, 1f), new Color(0.19f, 0.22f, 0.26f, 1f), -10);
                CreateWall("NorthWall", placeholderSprite, new Vector3(0f, 4.6f, 0f), new Vector2(14.5f, 0.5f));
                CreateWall("SouthWall", placeholderSprite, new Vector3(0f, -4.6f, 0f), new Vector2(14.5f, 0.5f));
                CreateWall("EastWall", placeholderSprite, new Vector3(7.2f, 0f, 0f), new Vector2(0.5f, 9f));
                CreateWall("WestWall", placeholderSprite, new Vector3(-7.2f, 0f, 0f), new Vector2(0.5f, 9f));

                GameObject respawnPoint = new GameObject("RespawnPoint");
                respawnPoint.transform.position = new Vector3(-4.5f, 0f, 0f);

                GameObject gameManagerObject = new GameObject("GameManager");
                GameManager gameManager = gameManagerObject.AddComponent<GameManager>();

                GameObject playerObject = CreatePlayer(placeholderSprite, playerOne, playerTwo, gameManager);
                PlayerController playerController = playerObject.GetComponent<PlayerController>();

                GameObject enemyObject = CreateEnemy(placeholderSprite, enemyDefinition, playerController);
                enemyObject.transform.position = new Vector3(3.5f, 0f, 0f);

                EnsureCombatHealthBars(placeholderSprite, camera, gameManagerObject, playerObject, enemyObject);

                SetObjectReference(gameManager, "player", playerController);
                SetObjectReference(gameManager, "respawnPoint", respawnPoint.transform);

                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            catch (InvalidOperationException exception)
            {
                Debug.LogWarning($"Nebulamon starter scene generation was postponed: {exception.Message}");
                throw;
            }
            finally
            {
                if (previousSetup != null && previousSetup.Length > 0)
                {
                    EditorSceneManager.RestoreSceneManagerSetup(previousSetup);
                }
            }
        }

        private static void SyncCombatTestScene(Scene scene, Sprite placeholderSprite)
        {
            GameObject playerObject = GameObject.Find("PlayerRoot");
            GameObject enemyObject = GameObject.Find("TrainingShade");

            if (playerObject == null || enemyObject == null)
            {
                Debug.LogWarning("Combat test scene sync skipped because PlayerRoot or TrainingShade was not found.");
                return;
            }

            bool changed = false;
            RemoveAttackAnimationController(playerObject, ref changed);
            RemoveAttackAnimationController(enemyObject, ref changed);
            ConfigureCombatMotion(playerObject, ref changed);
            ConfigureCombatMotion(enemyObject, ref changed);
            ConfigureAnimatorSupport(playerObject, ref changed);
            ConfigureAnimatorSupport(enemyObject, ref changed);
            ConfigurePlayerLockOnAndInput(playerObject, ref changed);
            ConfigureEnemyAI(enemyObject, ref changed);
            ConfigureMonsterVisuals(playerObject, enemyObject, ref changed);
            changed |= RemoveSceneObject("SmallCrystal");

            Camera sceneCamera = Camera.main;
            GameObject gameManagerObject = GameObject.Find("GameManager");
            changed |= EnsureCombatHealthBars(placeholderSprite, sceneCamera, gameManagerObject, playerObject, enemyObject);
            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(scene);
            }

            EditorSceneManager.SaveScene(scene);
        }

        private static GameObject CreatePlayer(Sprite placeholderSprite, MonsterDefinition playerOne, MonsterDefinition playerTwo, GameManager gameManager)
        {
            GameObject playerObject = new GameObject("PlayerRoot");
            playerObject.transform.position = new Vector3(-3.5f, 0f, 0f);

            var rigidbody = playerObject.AddComponent<Rigidbody2D>();
            rigidbody.gravityScale = 0f;
            rigidbody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rigidbody.interpolation = RigidbodyInterpolation2D.Interpolate;
            rigidbody.constraints = RigidbodyConstraints2D.FreezeRotation;

            CircleCollider2D collider = playerObject.AddComponent<CircleCollider2D>();
            collider.radius = 0.35f;

            MonsterStats stats = playerObject.AddComponent<MonsterStats>();
            SetEnum(stats, "team", (int)TeamAlignment.Player);
            SetBool(stats, "initializeFromDefaultDefinition", false);

            MovementController movement = playerObject.AddComponent<MovementController>();
            SetObjectReference(movement, "monsterStats", stats);
            SetObjectReference(movement, "rb", rigidbody);

            LockOnSystem lockOn = playerObject.AddComponent<LockOnSystem>();
            SetObjectReference(lockOn, "owner", stats);
            SetFloat(lockOn, "lockRange", 8f);
            SetBool(lockOn, "autoLockSingleTarget", true);

            CombatController combat = playerObject.AddComponent<CombatController>();
            SetObjectReference(combat, "monsterStats", stats);
            SetObjectReference(combat, "movementController", movement);
            ConfigureCombatController(combat, dashDistance: 1.12f, dashDuration: 0.12f, knockbackDistance: 0.48f, knockbackDuration: 0.34f);

            MonsterSwitcher switcher = playerObject.AddComponent<MonsterSwitcher>();
            SetObjectReference(switcher, "activeMonsterStats", stats);
            SetObjectReference(switcher, "movementController", movement);
            SetFloat(switcher, "switchCooldown", 1.1f);

            PlayerController playerController = playerObject.AddComponent<PlayerController>();
            SetObjectReference(playerController, "movementController", movement);
            SetObjectReference(playerController, "lockOnSystem", lockOn);
            SetObjectReference(playerController, "combatController", combat);
            SetObjectReference(playerController, "monsterSwitcher", switcher);
            SetObjectReference(playerController, "gameManager", gameManager);
            ConfigurePlayerControllerInput(playerController);

            MonsterAnimatorDriver animatorDriver = playerObject.AddComponent<MonsterAnimatorDriver>();
            ConfigureAnimatorDriver(animatorDriver, movement, combat, stats);

            GameObject visualOne = CreateSpriteChild(playerObject.transform, "StarterAzureVisual", ResolveMonsterSprite(playerOne, placeholderSprite), new Vector3(0f, 0f, 0f), new Vector3(0.75f, 0.75f, 1f), ResolveMonsterTint(playerOne, new Color(0.26f, 0.61f, 0.98f, 1f)), 10);
            EnsureMonsterSpritePresenter(visualOne, null, playerOne);
            GameObject visualTwo = CreateSpriteChild(playerObject.transform, "StarterVerdantVisual", ResolveMonsterSprite(playerTwo, placeholderSprite), new Vector3(0f, 0f, 0f), new Vector3(0.75f, 0.75f, 1f), ResolveMonsterTint(playerTwo, new Color(0.22f, 0.83f, 0.44f, 1f)), 10);
            EnsureMonsterSpritePresenter(visualTwo, null, playerTwo);

            SerializedObject switcherObject = new SerializedObject(switcher);
            SerializedProperty teamProperty = switcherObject.FindProperty("team");
            teamProperty.arraySize = 2;
            teamProperty.GetArrayElementAtIndex(0).FindPropertyRelative("definition").objectReferenceValue = playerOne;
            teamProperty.GetArrayElementAtIndex(0).FindPropertyRelative("visualRoot").objectReferenceValue = visualOne;
            teamProperty.GetArrayElementAtIndex(1).FindPropertyRelative("definition").objectReferenceValue = playerTwo;
            teamProperty.GetArrayElementAtIndex(1).FindPropertyRelative("visualRoot").objectReferenceValue = visualTwo;
            switcherObject.FindProperty("startingActiveIndex").intValue = 0;
            switcherObject.ApplyModifiedPropertiesWithoutUndo();

            return playerObject;
        }

        private static GameObject CreateEnemy(Sprite placeholderSprite, MonsterDefinition enemyDefinition, PlayerController playerController)
        {
            GameObject enemyObject = new GameObject("TrainingShade");

            SpriteRenderer spriteRenderer = enemyObject.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = ResolveMonsterSprite(enemyDefinition, placeholderSprite);
            spriteRenderer.color = ResolveMonsterTint(enemyDefinition, new Color(0.92f, 0.3f, 0.34f, 1f));
            spriteRenderer.sortingOrder = 10;

            enemyObject.transform.localScale = new Vector3(0.8f, 0.8f, 1f);

            var rigidbody = enemyObject.AddComponent<Rigidbody2D>();
            rigidbody.gravityScale = 0f;
            rigidbody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rigidbody.interpolation = RigidbodyInterpolation2D.Interpolate;
            rigidbody.constraints = RigidbodyConstraints2D.FreezeRotation;

            CircleCollider2D collider = enemyObject.AddComponent<CircleCollider2D>();
            collider.radius = 0.35f;

            MonsterStats stats = enemyObject.AddComponent<MonsterStats>();
            SetObjectReference(stats, "defaultDefinition", enemyDefinition);
            SetEnum(stats, "team", (int)TeamAlignment.Enemy);
            SetBool(stats, "initializeFromDefaultDefinition", true);

            MovementController movement = enemyObject.AddComponent<MovementController>();
            SetObjectReference(movement, "monsterStats", stats);
            SetObjectReference(movement, "rb", rigidbody);

            CombatController combat = enemyObject.AddComponent<CombatController>();
            SetObjectReference(combat, "monsterStats", stats);
            SetObjectReference(combat, "movementController", movement);
            ConfigureCombatController(combat, dashDistance: 1.02f, dashDuration: 0.12f, knockbackDistance: 0.42f, knockbackDuration: 0.34f);

            EnemyAIController enemyAI = enemyObject.AddComponent<EnemyAIController>();
            SetObjectReference(enemyAI, "monsterStats", stats);
            SetObjectReference(enemyAI, "movementController", movement);
            SetObjectReference(enemyAI, "combatController", combat);
            SetObjectReference(enemyAI, "playerController", playerController);
            ConfigureEnemyAI(enemyAI);
            MonsterAnimatorDriver animatorDriver = enemyObject.AddComponent<MonsterAnimatorDriver>();
            ConfigureAnimatorDriver(animatorDriver, movement, combat, stats);
            EnsureMonsterSpritePresenter(enemyObject, stats, null);

            return enemyObject;
        }

        private static void ConfigureCombatMotion(GameObject actorObject, ref bool changed)
        {
            if (actorObject == null)
            {
                return;
            }

            CombatController combatController = actorObject.GetComponent<CombatController>();
            MonsterStats stats = actorObject.GetComponent<MonsterStats>();

            if (combatController != null)
            {
                if (stats != null && stats.Team == TeamAlignment.Player)
                {
                    ConfigureCombatController(combatController, dashDistance: 1.12f, dashDuration: 0.12f, knockbackDistance: 0.48f, knockbackDuration: 0.34f);
                }
                else
                {
                    ConfigureCombatController(combatController, dashDistance: 1.02f, dashDuration: 0.12f, knockbackDistance: 0.42f, knockbackDuration: 0.34f);
                }

                changed = true;
            }

            if (stats != null)
            {
                SetFloat(stats, "defaultKnockbackDistance", 0.38f);
                SetFloat(stats, "defaultKnockbackDuration", 0.34f);
                changed = true;
            }
        }

        private static void ConfigurePlayerLockOnAndInput(GameObject playerObject, ref bool changed)
        {
            if (playerObject == null)
            {
                return;
            }

            LockOnSystem lockOnSystem = playerObject.GetComponent<LockOnSystem>();
            if (lockOnSystem != null)
            {
                SetBool(lockOnSystem, "autoLockSingleTarget", true);
                changed = true;
            }

            PlayerController playerController = playerObject.GetComponent<PlayerController>();
            if (playerController != null)
            {
                ConfigurePlayerControllerInput(playerController);
                changed = true;
            }
        }

        private static void ConfigurePlayerControllerInput(PlayerController playerController)
        {
            SetString(playerController, "attackButton", "Fire1");
            SetString(playerController, "fireballButton", "Fire2");
            SetEnum(playerController, "alternateAttackKey", (int)KeyCode.X);
            SetEnum(playerController, "alternateFireballKey", (int)KeyCode.Z);
        }

        private static void ConfigureAnimatorSupport(GameObject actorObject, ref bool changed)
        {
            if (actorObject == null)
            {
                return;
            }

            MonsterAnimatorDriver animatorDriver = actorObject.GetComponent<MonsterAnimatorDriver>();
            if (animatorDriver == null)
            {
                animatorDriver = actorObject.AddComponent<MonsterAnimatorDriver>();
                changed = true;
            }

            MovementController movement = actorObject.GetComponent<MovementController>();
            CombatController combat = actorObject.GetComponent<CombatController>();
            MonsterStats stats = actorObject.GetComponent<MonsterStats>();
            ConfigureAnimatorDriver(animatorDriver, movement, combat, stats);
            changed = true;
        }

        private static void RemoveAttackAnimationController(GameObject actorObject, ref bool changed)
        {
            if (actorObject == null)
            {
                return;
            }

            MonoBehaviour[] components = actorObject.GetComponents<MonoBehaviour>();
            for (int index = 0; index < components.Length; index++)
            {
                MonoBehaviour component = components[index];
                if (component == null || component.GetType().Name != "AttackAnimationController")
                {
                    continue;
                }

                UnityEngine.Object.DestroyImmediate(component, true);
                changed = true;
            }

            changed |= GameObjectUtility.RemoveMonoBehavioursWithMissingScript(actorObject) > 0;
        }

        private static void ConfigureCombatController(
            CombatController combatController,
            float dashDistance,
            float dashDuration,
            float knockbackDistance,
            float knockbackDuration)
        {
            SetFloat(combatController, "attackDashDistance", dashDistance);
            SetFloat(combatController, "attackDashDuration", dashDuration);
            SetFloat(combatController, "knockbackDistance", knockbackDistance);
            SetFloat(combatController, "knockbackDuration", knockbackDuration);
        }

        private static void ConfigureAnimatorDriver(
            MonsterAnimatorDriver animatorDriver,
            MovementController movementController,
            CombatController combatController,
            MonsterStats monsterStats)
        {
            SetObjectReference(animatorDriver, "movementController", movementController);
            SetObjectReference(animatorDriver, "combatController", combatController);
            SetObjectReference(animatorDriver, "monsterStats", monsterStats);
        }

        private static void ConfigureEnemyAI(GameObject enemyObject, ref bool changed)
        {
            if (enemyObject == null)
            {
                return;
            }

            EnemyAIController enemyAI = enemyObject.GetComponent<EnemyAIController>();
            if (enemyAI == null)
            {
                return;
            }

            ConfigureEnemyAI(enemyAI);
            changed = true;
        }

        private static void ConfigureEnemyAI(EnemyAIController enemyAI)
        {
            SetFloat(enemyAI, "chaseRange", 16.25f);
            SetFloat(enemyAI, "disengageRange", 22f);
            SetFloat(enemyAI, "fireballComfortRange", 4.7f);
            SetFloat(enemyAI, "strafeRangePadding", 3.05f);
            SetFloat(enemyAI, "dodgeCooldown", 1.55f);
            SetFloat(enemyAI, "dodgeChanceWhenPressured", 0.035f);
            SetFloat(enemyAI, "rangedStrategyMinDistance", 3f);
            SetFloat(enemyAI, "reservedMeleeChainCount", 1.8f);
            SetFloat(enemyAI, "closeRangeFireballSpareEnergy", 2f);
            SetFloat(enemyAI, "exhaustedEnergyThreshold", 0.5f);
            SetFloat(enemyAI, "recoveryEnergyThreshold", 18f);
            SetFloat(enemyAI, "lowEnergyRetreatRangeMultiplier", 2.45f);
            SetFloat(enemyAI, "retreatProbeDistance", 1.25f);
            SetFloat(enemyAI, "corneredMovementThreshold", 0.04f);
            SetFloat(enemyAI, "corneredStuckDuration", 0.22f);
            SetFloat(enemyAI, "openingAssessmentDuration", 0.72f);
            SetFloat(enemyAI, "openingFireballInterval", 0.82f);
            SetFloat(enemyAI, "hitAndRunRetreatDuration", 0.48f);
            SetFloat(enemyAI, "retreatPassThroughRange", 2.3f);
            SetFloat(enemyAI, "retreatAttackLineAvoidanceWeight", 1.4f);
            SetFloat(enemyAI, "retreatMeleeFollowThroughDistance", 1.05f);
            SetFloat(enemyAI, "retreatMeleeFollowThroughDuration", 0.18f);
        }

        private static void ConfigureMonsterVisuals(GameObject playerObject, GameObject enemyObject, ref bool changed)
        {
            if (playerObject != null)
            {
                MonsterSwitcher switcher = playerObject.GetComponent<MonsterSwitcher>();
                if (switcher != null)
                {
                    SerializedObject switcherObject = new SerializedObject(switcher);
                    SerializedProperty teamProperty = switcherObject.FindProperty("team");
                    if (teamProperty != null)
                    {
                        for (int index = 0; index < teamProperty.arraySize; index++)
                        {
                            SerializedProperty member = teamProperty.GetArrayElementAtIndex(index);
                            var definition = member.FindPropertyRelative("definition").objectReferenceValue as MonsterDefinition;
                            var visualRoot = member.FindPropertyRelative("visualRoot").objectReferenceValue as GameObject;
                            if (EnsureMonsterSpritePresenter(visualRoot, null, definition))
                            {
                                changed = true;
                            }
                        }
                    }
                }
            }

            if (enemyObject != null)
            {
                MonsterStats enemyStats = enemyObject.GetComponent<MonsterStats>();
                if (EnsureMonsterSpritePresenter(enemyObject, enemyStats, null))
                {
                    changed = true;
                }
            }
        }

        private static bool EnsureMonsterSpritePresenter(GameObject targetObject, MonsterStats monsterStats, MonsterDefinition definitionOverride)
        {
            if (targetObject == null)
            {
                return false;
            }

            SpriteRenderer spriteRenderer = targetObject.GetComponent<SpriteRenderer>();
            if (spriteRenderer == null)
            {
                return false;
            }

            bool changed = false;
            MonsterSpritePresenter presenter = targetObject.GetComponent<MonsterSpritePresenter>();
            if (presenter == null)
            {
                presenter = targetObject.AddComponent<MonsterSpritePresenter>();
                changed = true;
            }

            SerializedObject presenterObject = new SerializedObject(presenter);
            SerializedProperty monsterStatsProperty = presenterObject.FindProperty("monsterStats");
            SerializedProperty targetRendererProperty = presenterObject.FindProperty("targetRenderer");
            SerializedProperty definitionOverrideProperty = presenterObject.FindProperty("definitionOverride");

            if (monsterStatsProperty != null && monsterStatsProperty.objectReferenceValue != monsterStats)
            {
                monsterStatsProperty.objectReferenceValue = monsterStats;
                changed = true;
            }

            if (targetRendererProperty != null && targetRendererProperty.objectReferenceValue != spriteRenderer)
            {
                targetRendererProperty.objectReferenceValue = spriteRenderer;
                changed = true;
            }

            if (definitionOverrideProperty != null && definitionOverrideProperty.objectReferenceValue != definitionOverride)
            {
                definitionOverrideProperty.objectReferenceValue = definitionOverride;
                changed = true;
            }

            presenterObject.ApplyModifiedPropertiesWithoutUndo();
            presenter.RefreshSprite();
            return changed;
        }

        private static Sprite ResolveMonsterSprite(MonsterDefinition definition, Sprite fallbackSprite)
        {
            if (definition == null)
            {
                return fallbackSprite;
            }

            if (definition.OverworldSprite != null)
            {
                return definition.OverworldSprite;
            }

            return definition.PortraitSprite != null ? definition.PortraitSprite : fallbackSprite;
        }

        private static Color ResolveMonsterTint(MonsterDefinition definition, Color fallbackColor)
        {
            return definition != null && (definition.OverworldSprite != null || definition.PortraitSprite != null)
                ? Color.white
                : fallbackColor;
        }

        private static bool RemoveSceneObject(string objectName)
        {
            GameObject sceneObject = GameObject.Find(objectName);
            if (sceneObject == null)
            {
                return false;
            }

            UnityEngine.Object.DestroyImmediate(sceneObject);
            return true;
        }

        private static bool EnsureCombatHealthBars(
            Sprite placeholderSprite,
            Camera sceneCamera,
            GameObject gameManagerObject,
            GameObject playerObject,
            GameObject enemyObject)
        {
            bool changed = false;

            MonsterStats playerStats = playerObject != null ? playerObject.GetComponent<MonsterStats>() : null;
            MonsterStats enemyStats = enemyObject != null ? enemyObject.GetComponent<MonsterStats>() : null;
            CombatHealthBarCoordinator coordinator = gameManagerObject != null
                ? gameManagerObject.GetComponent<CombatHealthBarCoordinator>()
                : null;

            if (coordinator == null && gameManagerObject != null)
            {
                coordinator = gameManagerObject.AddComponent<CombatHealthBarCoordinator>();
                changed = true;
            }

            WorldSpaceHealthBar playerWorldBar = null;
            WorldSpaceHealthBar enemyWorldBar = null;
            WorldSpaceHealthBar playerHudBar = null;
            WorldSpaceHealthBar enemyHudBar = null;
            WorldSpaceHealthBar playerEnergyHudBar = null;
            WorldSpaceHealthBar enemyEnergyHudBar = null;

            if (playerStats != null)
            {
                playerWorldBar = CreateOrUpdateStatusBar(
                    "PlayerHealthBar",
                    placeholderSprite,
                    sceneCamera,
                    playerStats,
                    playerObject.transform,
                    BarTrackedValue.Health,
                    HealthBarPositionMode.FollowTarget,
                    new Vector3(0f, 0.95f, 0f),
                    new Vector2(0.1f, 0.92f),
                    new Vector3(1.5f, 0.18f, 1f),
                    new Vector3(1.5f, 0.14f, 1f),
                    new Color(0.24f, 0.93f, 0.42f, 1f),
                    new Color(0.12f, 0.12f, 0.12f, 0.8f),
                    30,
                    31,
                    ref changed);

                playerHudBar = CreateOrUpdateStatusBar(
                    "PlayerHudHealthBar",
                    placeholderSprite,
                    sceneCamera,
                    playerStats,
                    null,
                    BarTrackedValue.Health,
                    HealthBarPositionMode.CameraViewportAnchor,
                    Vector3.zero,
                    new Vector2(0.16f, 0.91f),
                    new Vector3(2.6f, 0.24f, 1f),
                    new Vector3(2.48f, 0.16f, 1f),
                    new Color(0.24f, 0.93f, 0.42f, 1f),
                    new Color(0.1f, 0.1f, 0.1f, 0.9f),
                    40,
                    41,
                    ref changed);

                playerEnergyHudBar = CreateOrUpdateStatusBar(
                    "PlayerHudEnergyBar",
                    placeholderSprite,
                    sceneCamera,
                    playerStats,
                    null,
                    BarTrackedValue.Energy,
                    HealthBarPositionMode.CameraViewportAnchor,
                    Vector3.zero,
                    new Vector2(0.16f, 0.865f),
                    new Vector3(2.6f, 0.18f, 1f),
                    new Vector3(2.48f, 0.12f, 1f),
                    new Color(0.3f, 0.8f, 1f, 1f),
                    new Color(0.08f, 0.11f, 0.16f, 0.94f),
                    40,
                    41,
                    ref changed);
            }

            if (enemyStats != null)
            {
                enemyWorldBar = CreateOrUpdateStatusBar(
                    "EnemyHealthBar",
                    placeholderSprite,
                    sceneCamera,
                    enemyStats,
                    enemyObject.transform,
                    BarTrackedValue.Health,
                    HealthBarPositionMode.FollowTarget,
                    new Vector3(0f, 0.95f, 0f),
                    new Vector2(0.9f, 0.92f),
                    new Vector3(1.5f, 0.18f, 1f),
                    new Vector3(1.5f, 0.14f, 1f),
                    new Color(1f, 0.37f, 0.2f, 1f),
                    new Color(0.12f, 0.12f, 0.12f, 0.8f),
                    30,
                    31,
                    ref changed);

                enemyHudBar = CreateOrUpdateStatusBar(
                    "EnemyHudHealthBar",
                    placeholderSprite,
                    sceneCamera,
                    enemyStats,
                    null,
                    BarTrackedValue.Health,
                    HealthBarPositionMode.CameraViewportAnchor,
                    Vector3.zero,
                    new Vector2(0.84f, 0.91f),
                    new Vector3(2.6f, 0.24f, 1f),
                    new Vector3(2.48f, 0.16f, 1f),
                    new Color(1f, 0.37f, 0.2f, 1f),
                    new Color(0.1f, 0.1f, 0.1f, 0.9f),
                    40,
                    41,
                    ref changed);

                enemyEnergyHudBar = CreateOrUpdateStatusBar(
                    "EnemyHudEnergyBar",
                    placeholderSprite,
                    sceneCamera,
                    enemyStats,
                    null,
                    BarTrackedValue.Energy,
                    HealthBarPositionMode.CameraViewportAnchor,
                    Vector3.zero,
                    new Vector2(0.84f, 0.865f),
                    new Vector3(2.6f, 0.18f, 1f),
                    new Vector3(2.48f, 0.12f, 1f),
                    new Color(1f, 0.75f, 0.28f, 1f),
                    new Color(0.16f, 0.11f, 0.08f, 0.94f),
                    40,
                    41,
                    ref changed);
            }

            if (coordinator != null)
            {
                var serializedCoordinator = new SerializedObject(coordinator);
                serializedCoordinator.FindProperty("playerStats").objectReferenceValue = playerStats;
                serializedCoordinator.FindProperty("enemyStats").objectReferenceValue = enemyStats;
                serializedCoordinator.FindProperty("playerHudBar").objectReferenceValue = playerHudBar;
                serializedCoordinator.FindProperty("enemyHudBar").objectReferenceValue = enemyHudBar;
                serializedCoordinator.FindProperty("playerEnergyHudBar").objectReferenceValue = playerEnergyHudBar;
                serializedCoordinator.FindProperty("enemyEnergyHudBar").objectReferenceValue = enemyEnergyHudBar;

                SerializedProperty worldBarsProperty = serializedCoordinator.FindProperty("worldBars");
                worldBarsProperty.arraySize = 2;
                worldBarsProperty.GetArrayElementAtIndex(0).objectReferenceValue = playerWorldBar;
                worldBarsProperty.GetArrayElementAtIndex(1).objectReferenceValue = enemyWorldBar;
                serializedCoordinator.ApplyModifiedPropertiesWithoutUndo();
            }

            return changed;
        }

        private static WorldSpaceHealthBar CreateOrUpdateStatusBar(
            string rootName,
            Sprite sprite,
            Camera sceneCamera,
            MonsterStats targetStats,
            Transform followTarget,
            BarTrackedValue trackedValue,
            HealthBarPositionMode positionMode,
            Vector3 worldOffset,
            Vector2 viewportAnchor,
            Vector3 backgroundScale,
            Vector3 fillScale,
            Color fillColor,
            Color backgroundColor,
            int backgroundSortingOrder,
            int fillSortingOrder,
            ref bool changed)
        {
            GameObject barRoot = GameObject.Find(rootName);
            if (barRoot == null)
            {
                barRoot = new GameObject(rootName);
                changed = true;
            }

            Transform backgroundTransform = FindOrCreateChild(barRoot.transform, "Background", ref changed);
            Transform fillPivotTransform = FindOrCreateChild(barRoot.transform, "FillPivot", ref changed);
            Transform fillTransform = FindOrCreateChild(fillPivotTransform, "Fill", ref changed);

            SpriteRenderer backgroundRenderer = GetOrCreateSpriteRenderer(backgroundTransform.gameObject, ref changed);
            SpriteRenderer fillRenderer = GetOrCreateSpriteRenderer(fillTransform.gameObject, ref changed);
            WorldSpaceHealthBar healthBar = barRoot.GetComponent<WorldSpaceHealthBar>();
            if (healthBar == null)
            {
                healthBar = barRoot.AddComponent<WorldSpaceHealthBar>();
                changed = true;
            }

            barRoot.transform.position = followTarget != null ? followTarget.position + worldOffset : Vector3.zero;
            barRoot.transform.rotation = Quaternion.identity;
            barRoot.transform.localScale = Vector3.one;

            backgroundTransform.localPosition = Vector3.zero;
            backgroundTransform.localRotation = Quaternion.identity;
            backgroundTransform.localScale = backgroundScale;

            fillPivotTransform.localPosition = new Vector3(-(backgroundScale.x * 0.5f), 0f, 0f);
            fillPivotTransform.localRotation = Quaternion.identity;
            fillPivotTransform.localScale = Vector3.one;

            fillTransform.localPosition = new Vector3(fillScale.x * 0.5f, 0f, 0f);
            fillTransform.localRotation = Quaternion.identity;
            fillTransform.localScale = fillScale;

            backgroundRenderer.sprite = sprite;
            backgroundRenderer.color = backgroundColor;
            backgroundRenderer.sortingOrder = backgroundSortingOrder;

            fillRenderer.sprite = sprite;
            fillRenderer.color = fillColor;
            fillRenderer.sortingOrder = fillSortingOrder;

            SetObjectReference(healthBar, "targetStats", targetStats);
            SetObjectReference(healthBar, "followTarget", followTarget);
            SetEnum(healthBar, "trackedValue", (int)trackedValue);
            SetEnum(healthBar, "positionMode", (int)positionMode);
            SetVector3(healthBar, "worldOffset", worldOffset);
            SetVector3(healthBar, "fullFillPivotScale", new Vector3(
                backgroundScale.x / Mathf.Max(0.001f, fillScale.x),
                1f,
                1f));
            SetObjectReference(healthBar, "targetCamera", sceneCamera);
            SetVector2(healthBar, "viewportAnchor", viewportAnchor);
            SetFloat(healthBar, "viewportDepth", 10f);
            SetObjectReference(healthBar, "fillPivot", fillPivotTransform);
            SetObjectReference(healthBar, "backgroundRenderer", backgroundRenderer);
            SetObjectReference(healthBar, "fillRenderer", fillRenderer);
            SetBool(healthBar, "hideWhenTargetMissing", true);
            SetBool(healthBar, "hideWhenDefeated", false);
            healthBar.SetTrackedValue(trackedValue);
            healthBar.SetPositionMode(positionMode);
            healthBar.Bind(targetStats, followTarget);

            return healthBar;
        }

        private static GameObject CreateWall(string name, Sprite sprite, Vector3 position, Vector2 size)
        {
            GameObject wall = CreateSpriteObject(name, sprite, position, new Vector3(size.x, size.y, 1f), new Color(0.32f, 0.36f, 0.42f, 1f), -5);
            BoxCollider2D collider = wall.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;
            return wall;
        }

        private static GameObject CreateSpriteObject(
            string name,
            Sprite sprite,
            Vector3 position,
            Vector3 scale,
            Color color,
            int sortingOrder)
        {
            GameObject gameObject = new GameObject(name);
            gameObject.transform.position = position;
            gameObject.transform.localScale = scale;

            SpriteRenderer spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            spriteRenderer.color = color;
            spriteRenderer.sortingOrder = sortingOrder;

            return gameObject;
        }

        private static GameObject CreateSpriteChild(
            Transform parent,
            string name,
            Sprite sprite,
            Vector3 localPosition,
            Vector3 localScale,
            Color color,
            int sortingOrder)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(parent);
            child.transform.localPosition = localPosition;
            child.transform.localRotation = Quaternion.identity;
            child.transform.localScale = localScale;

            SpriteRenderer spriteRenderer = child.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            spriteRenderer.color = color;
            spriteRenderer.sortingOrder = sortingOrder;

            return child;
        }

        private static Transform FindOrCreateChild(Transform parent, string childName, ref bool changed)
        {
            Transform child = parent.Find(childName);
            if (child != null)
            {
                return child;
            }

            var childObject = new GameObject(childName);
            childObject.transform.SetParent(parent);
            childObject.transform.localPosition = Vector3.zero;
            childObject.transform.localRotation = Quaternion.identity;
            childObject.transform.localScale = Vector3.one;
            changed = true;
            return childObject.transform;
        }

        private static SpriteRenderer GetOrCreateSpriteRenderer(GameObject gameObject, ref bool changed)
        {
            SpriteRenderer spriteRenderer = gameObject.GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                return spriteRenderer;
            }

            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            changed = true;
            return spriteRenderer;
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            var existingScenes = EditorBuildSettings.scenes;
            foreach (EditorBuildSettingsScene scene in existingScenes)
            {
                if (scene.path == scenePath)
                {
                    return;
                }
            }

            var updatedScenes = new EditorBuildSettingsScene[existingScenes.Length + 1];
            for (int index = 0; index < existingScenes.Length; index++)
            {
                updatedScenes[index] = existingScenes[index];
            }

            updatedScenes[existingScenes.Length] = new EditorBuildSettingsScene(scenePath, true);
            EditorBuildSettings.scenes = updatedScenes;
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath))
            {
                return;
            }

            string[] parts = assetPath.Split('/');
            string currentPath = parts[0];
            for (int index = 1; index < parts.Length; index++)
            {
                string nextPath = currentPath + "/" + parts[index];
                if (!AssetDatabase.IsValidFolder(nextPath))
                {
                    AssetDatabase.CreateFolder(currentPath, parts[index]);
                }

                currentPath = nextPath;
            }
        }

        private static string ToAbsoluteProjectPath(string assetPath)
        {
            string projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? Application.dataPath;
            return Path.Combine(projectRoot, assetPath);
        }

        private static void SetObjectReference(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
        {
            var serializedObject = new SerializedObject(target);
            serializedObject.FindProperty(propertyName).objectReferenceValue = value;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloat(UnityEngine.Object target, string propertyName, float value)
        {
            var serializedObject = new SerializedObject(target);
            serializedObject.FindProperty(propertyName).floatValue = value;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetVector3(UnityEngine.Object target, string propertyName, Vector3 value)
        {
            var serializedObject = new SerializedObject(target);
            serializedObject.FindProperty(propertyName).vector3Value = value;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetVector2(UnityEngine.Object target, string propertyName, Vector2 value)
        {
            var serializedObject = new SerializedObject(target);
            serializedObject.FindProperty(propertyName).vector2Value = value;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetBool(UnityEngine.Object target, string propertyName, bool value)
        {
            var serializedObject = new SerializedObject(target);
            serializedObject.FindProperty(propertyName).boolValue = value;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetString(UnityEngine.Object target, string propertyName, string value)
        {
            var serializedObject = new SerializedObject(target);
            serializedObject.FindProperty(propertyName).stringValue = value;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetEnum(UnityEngine.Object target, string propertyName, int value)
        {
            var serializedObject = new SerializedObject(target);
            serializedObject.FindProperty(propertyName).enumValueIndex = value;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
