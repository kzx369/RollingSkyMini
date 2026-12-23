using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RollingSkyMini.EditorTools
{
    /// <summary>
    /// 编辑器一键搭建脚本：自动生成材质、8 种赛道预制体、完整 MainGame 场景及 UI，
    /// 支持在 Unity 菜单栏点 RollingSky/Rebuild Scene，也支持命令行批处理调用。
    /// </summary>
    public static class RollingSkySceneSetup
    {
        private const int GroundLayerIndex = 6;
        private const string GroundLayerName = "Ground";
        private const string ObstacleTagName = "Obstacle";

        [MenuItem("RollingSky/Rebuild MainGame Scene & Prefabs")]
        public static void BuildProjectMenu()
        {
            BuildAll();
            Debug.Log("[RollingSky] 场景、材质与预制体已全部重建完成！请直接点击 Play 试玩。");
        }

        public static void BuildProjectBatch()
        {
            BuildAll();
        }

        private static void BuildAll()
        {
            EnsureFolders();
            EnsureTagAndLayer();

            Material matBall = CreateStandardMaterial("Assets/Materials/Mat_PlayerBall.mat", new Color(0.18f, 0.88f, 1.0f), 0.25f, 0.8f, new Color(0.05f, 0.35f, 0.55f));
            Material matTileA = CreateStandardMaterial("Assets/Materials/Mat_TileA.mat", new Color(0.84f, 0.90f, 0.98f), 0.1f, 0.45f, Color.black);
            Material matTileB = CreateStandardMaterial("Assets/Materials/Mat_TileB.mat", new Color(0.32f, 0.58f, 0.92f), 0.1f, 0.45f, Color.black);
            Material matObstacle = CreateStandardMaterial("Assets/Materials/Mat_Obstacle.mat", new Color(1.0f, 0.24f, 0.34f), 0.2f, 0.65f, new Color(0.45f, 0.04f, 0.10f));
            Material matJumpPad = CreateStandardMaterial("Assets/Materials/Mat_JumpPad.mat", new Color(1.0f, 0.84f, 0.12f), 0.2f, 0.7f, new Color(0.55f, 0.38f, 0.0f));
            Material matFragile = CreateStandardMaterial("Assets/Materials/Mat_FragileTile.mat", new Color(0.98f, 0.56f, 0.20f), 0.05f, 0.4f, new Color(0.25f, 0.10f, 0.0f));
            Material matGem = CreateStandardMaterial("Assets/Materials/Mat_Gem.mat", new Color(0.35f, 1.0f, 0.86f), 0.3f, 0.9f, new Color(0.10f, 0.55f, 0.45f));
            Material matTrail = CreateUnlitParticleMaterial("Assets/Materials/Mat_Trail.mat", Color.white);

            TrackChunk safeChunk = BuildSafeStartChunk(matTileA, matTileB, matGem);
            List<TrackChunk> obstacleChunks = new List<TrackChunk>
            {
                BuildSlalomPillarsChunk(matTileA, matTileB, matObstacle, matGem),
                BuildJumpGapChunk(matTileA, matTileB, matJumpPad, matGem),
                BuildMovingGatesChunk(matTileA, matTileB, matObstacle, matGem),
                BuildNarrowBridgeChunk(matTileA, matTileB, matGem),
                BuildFragilePathChunk(matTileA, matTileB, matFragile, matObstacle, matGem),
                BuildDoubleJumpRampChunk(matTileA, matTileB, matJumpPad, matObstacle, matGem),
                BuildSplitLanesChunk(matTileA, matTileB, matObstacle, matGem)
            };

            BuildMainScene(matBall, matTrail, matObstacle, safeChunk, obstacleChunks);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void EnsureFolders()
        {
            string[] folders =
            {
                "Assets/Materials",
                "Assets/Prefabs",
                "Assets/Prefabs/Chunks",
                "Assets/Scenes"
            };

            foreach (string path in folders)
            {
                if (!AssetDatabase.IsValidFolder(path))
                {
                    int slash = path.LastIndexOf('/');
                    string parent = path.Substring(0, slash);
                    string child = path.Substring(slash + 1);
                    AssetDatabase.CreateFolder(parent, child);
                }
            }
        }

        private static void EnsureTagAndLayer()
        {
            Object[] tagManagerAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagManagerAssets == null || tagManagerAssets.Length == 0) return;

            SerializedObject tagManager = new SerializedObject(tagManagerAssets[0]);

            SerializedProperty tagsProp = tagManager.FindProperty("tags");
            bool hasTag = false;
            for (int i = 0; i < tagsProp.arraySize; i++)
            {
                if (tagsProp.GetArrayElementAtIndex(i).stringValue == ObstacleTagName)
                {
                    hasTag = true;
                    break;
                }
            }
            if (!hasTag)
            {
                tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
                tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = ObstacleTagName;
            }

            SerializedProperty layersProp = tagManager.FindProperty("layers");
            if (layersProp.arraySize > GroundLayerIndex)
            {
                SerializedProperty groundLayerProp = layersProp.GetArrayElementAtIndex(GroundLayerIndex);
                if (string.IsNullOrEmpty(groundLayerProp.stringValue))
                {
                    groundLayerProp.stringValue = GroundLayerName;
                }
            }

            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Material CreateStandardMaterial(string assetPath, Color color, float metallic, float smoothness, Color emission)
        {
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            Shader shader = Shader.Find("Standard");
            Material mat = existing != null ? existing : new Material(shader);
            mat.shader = shader;
            mat.color = color;
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Glossiness", smoothness);

            if (emission.maxColorComponent > 0.01f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
            }

            if (existing == null)
            {
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        private static Material CreateUnlitParticleMaterial(string assetPath, Color tint)
        {
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("Particles/Standard Unlit");
            Material mat = existing != null ? existing : new Material(shader);
            mat.shader = shader;
            mat.color = tint;

            if (existing == null)
            {
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        // ==================== 8 种路段预制体生成器 ====================

        private static TrackChunk BuildSafeStartChunk(Material tileA, Material tileB, Material gemMat)
        {
            GameObject root = new GameObject("Chunk_00_SafeStart");
            TrackChunk chunk = root.AddComponent<TrackChunk>();
            chunk.chunkLength = 12f;

            CreateCheckerboardFloor(root.transform, 0, 12, -2, 2, tileA, tileB);
            CreateGem(root.transform, new Vector3(0f, 0.7f, 4f), gemMat);
            CreateGem(root.transform, new Vector3(0f, 0.7f, 7f), gemMat);
            CreateGem(root.transform, new Vector3(0f, 0.7f, 10f), gemMat);

            return SaveChunkPrefab(root, "Assets/Prefabs/Chunks/Chunk_00_SafeStart.prefab");
        }

        private static TrackChunk BuildSlalomPillarsChunk(Material tileA, Material tileB, Material obsMat, Material gemMat)
        {
            GameObject root = new GameObject("Chunk_01_SlalomPillars");
            TrackChunk chunk = root.AddComponent<TrackChunk>();
            chunk.chunkLength = 16f;

            CreateCheckerboardFloor(root.transform, 0, 16, -2, 2, tileA, tileB);

            // 拉大前后间距（7米）并适当收窄柱宽，给连续反拉闪避充足的反应空间
            CreateStaticObstacle(root.transform, new Vector3(-1.35f, 0.7f, 4f), new Vector3(2.1f, 1.4f, 0.85f), obsMat);
            CreateGem(root.transform, new Vector3(1.4f, 0.7f, 4f), gemMat);

            CreateStaticObstacle(root.transform, new Vector3(1.35f, 0.7f, 11f), new Vector3(2.1f, 1.4f, 0.85f), obsMat);
            CreateGem(root.transform, new Vector3(-1.4f, 0.7f, 11f), gemMat);

            return SaveChunkPrefab(root, "Assets/Prefabs/Chunks/Chunk_01_SlalomPillars.prefab");
        }

        private static TrackChunk BuildJumpGapChunk(Material tileA, Material tileB, Material padMat, Material gemMat)
        {
            GameObject root = new GameObject("Chunk_02_JumpGap");
            TrackChunk chunk = root.AddComponent<TrackChunk>();
            chunk.chunkLength = 14f;

            // 前 4.5 米地板 + 3.2 米虚空断崖 + 后 6.3 米安全落地区
            CreateCheckerboardFloor(root.transform, 0, 5, -2, 2, tileA, tileB);
            CreateCheckerboardFloor(root.transform, 8, 14, -2, 2, tileA, tileB);

            CreateJumpPad(root.transform, new Vector3(0f, 0.06f, 3.8f), new Vector3(4.6f, 0.12f, 1.1f), padMat);
            CreateGem(root.transform, new Vector3(0f, 2.0f, 6.2f), gemMat);
            CreateGem(root.transform, new Vector3(0f, 1.0f, 11f), gemMat);

            return SaveChunkPrefab(root, "Assets/Prefabs/Chunks/Chunk_02_JumpGap.prefab");
        }

        private static TrackChunk BuildMovingGatesChunk(Material tileA, Material tileB, Material obsMat, Material gemMat)
        {
            GameObject root = new GameObject("Chunk_03_MovingGates");
            TrackChunk chunk = root.AddComponent<TrackChunk>();
            chunk.chunkLength = 16f;

            CreateCheckerboardFloor(root.transform, 0, 16, -2, 2, tileA, tileB);

            CreateMovingObstacle(root.transform, new Vector3(0f, 0.65f, 4.5f), new Vector3(1.35f, 1.3f, 0.75f), obsMat, 1.65f, 1.85f, 0f);
            CreateMovingObstacle(root.transform, new Vector3(0f, 0.65f, 12f), new Vector3(1.35f, 1.3f, 0.75f), obsMat, 1.65f, 1.85f, Mathf.PI);

            CreateGem(root.transform, new Vector3(0f, 0.7f, 8f), gemMat);

            return SaveChunkPrefab(root, "Assets/Prefabs/Chunks/Chunk_03_MovingGates.prefab");
        }

        private static TrackChunk BuildNarrowBridgeChunk(Material tileA, Material tileB, Material gemMat)
        {
            GameObject root = new GameObject("Chunk_04_NarrowBridge");
            TrackChunk chunk = root.AddComponent<TrackChunk>();
            chunk.chunkLength = 12f;

            // 前后 2 米缓冲台，中间 8 米收窄为 2 格宽浮空桥
            CreateCheckerboardFloor(root.transform, 0, 2, -2, 2, tileA, tileB);
            CreateCheckerboardFloor(root.transform, 2, 10, 0, 1, tileA, tileB);
            CreateCheckerboardFloor(root.transform, 10, 12, -2, 2, tileA, tileB);

            CreateGem(root.transform, new Vector3(0.5f, 0.7f, 4.5f), gemMat);
            CreateGem(root.transform, new Vector3(0.5f, 0.7f, 6.5f), gemMat);
            CreateGem(root.transform, new Vector3(0.5f, 0.7f, 8.5f), gemMat);

            return SaveChunkPrefab(root, "Assets/Prefabs/Chunks/Chunk_04_NarrowBridge.prefab");
        }

        private static TrackChunk BuildFragilePathChunk(Material tileA, Material tileB, Material fragileMat, Material obsMat, Material gemMat)
        {
            GameObject root = new GameObject("Chunk_05_FragilePath");
            TrackChunk chunk = root.AddComponent<TrackChunk>();
            chunk.chunkLength = 12f;

            // 起始与结尾平台
            CreateCheckerboardFloor(root.transform, 0, 2, -2, 2, tileA, tileB);
            CreateCheckerboardFloor(root.transform, 10, 12, -2, 2, tileA, tileB);

            // 中间段：左侧实心但有障碍，右侧是会塌陷的橙色脆砖捷径
            CreateCheckerboardFloor(root.transform, 2, 10, -2, -1, tileA, tileB);
            CreateStaticObstacle(root.transform, new Vector3(-1.5f, 0.65f, 6f), new Vector3(1.4f, 1.3f, 0.9f), obsMat);

            for (int z = 2; z < 10; z++)
            {
                CreateFragileTile(root.transform, new Vector3(1f, -0.25f, z + 0.5f), new Vector3(1.9f, 0.5f, 0.96f), fragileMat);
            }
            CreateGem(root.transform, new Vector3(1f, 0.7f, 5f), gemMat);
            CreateGem(root.transform, new Vector3(1f, 0.7f, 8f), gemMat);

            return SaveChunkPrefab(root, "Assets/Prefabs/Chunks/Chunk_05_FragilePath.prefab");
        }

        private static TrackChunk BuildDoubleJumpRampChunk(Material tileA, Material tileB, Material padMat, Material obsMat, Material gemMat)
        {
            GameObject root = new GameObject("Chunk_06_DoubleJumpRamp");
            TrackChunk chunk = root.AddComponent<TrackChunk>();
            chunk.chunkLength = 16f;

            CreateCheckerboardFloor(root.transform, 0, 16, -2, 2, tileA, tileB);

            // 第一道全宽矮栏配宽跳板，落地后有足够距离再面对第二道中路立柱（可左右绕开，不会落地必撞）
            CreateJumpPad(root.transform, new Vector3(0f, 0.06f, 2.4f), new Vector3(4.2f, 0.12f, 1.0f), padMat);
            CreateStaticObstacle(root.transform, new Vector3(0f, 0.38f, 4.3f), new Vector3(4.8f, 0.75f, 0.65f), obsMat);
            CreateGem(root.transform, new Vector3(0f, 2.0f, 4.3f), gemMat);

            CreateStaticObstacle(root.transform, new Vector3(0f, 0.65f, 12.2f), new Vector3(1.8f, 1.3f, 0.8f), obsMat);
            CreateGem(root.transform, new Vector3(-1.6f, 0.7f, 12.2f), gemMat);
            CreateGem(root.transform, new Vector3(1.6f, 0.7f, 12.2f), gemMat);

            return SaveChunkPrefab(root, "Assets/Prefabs/Chunks/Chunk_06_DoubleJumpRamp.prefab");
        }

        private static TrackChunk BuildSplitLanesChunk(Material tileA, Material tileB, Material obsMat, Material gemMat)
        {
            GameObject root = new GameObject("Chunk_07_SplitLanes");
            TrackChunk chunk = root.AddComponent<TrackChunk>();
            chunk.chunkLength = 12f;

            CreateCheckerboardFloor(root.transform, 0, 2, -2, 2, tileA, tileB);
            CreateCheckerboardFloor(root.transform, 2, 10, -2, -1, tileA, tileB);
            CreateCheckerboardFloor(root.transform, 2, 10, 1, 2, tileA, tileB);
            CreateCheckerboardFloor(root.transform, 10, 12, -2, 2, tileA, tileB);

            CreateStaticObstacle(root.transform, new Vector3(-1.5f, 0.65f, 6f), new Vector3(0.9f, 1.3f, 0.9f), obsMat);
            CreateStaticObstacle(root.transform, new Vector3(1.5f, 0.65f, 7.5f), new Vector3(0.9f, 1.3f, 0.9f), obsMat);

            CreateGem(root.transform, new Vector3(-1.5f, 0.7f, 4f), gemMat);
            CreateGem(root.transform, new Vector3(1.5f, 0.7f, 5f), gemMat);
            CreateGem(root.transform, new Vector3(1.5f, 0.7f, 9f), gemMat);

            return SaveChunkPrefab(root, "Assets/Prefabs/Chunks/Chunk_07_SplitLanes.prefab");
        }

        private static void CreateCheckerboardFloor(Transform parent, int zStart, int zEnd, int xMin, int xMax, Material matA, Material matB)
        {
            for (int z = zStart; z < zEnd; z++)
            {
                for (int x = xMin; x <= xMax; x++)
                {
                    GameObject tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    tile.name = $"Tile_{x}_{z}";
                    tile.transform.SetParent(parent, false);
                    tile.transform.localPosition = new Vector3(x, -0.25f, z + 0.5f);
                    tile.transform.localScale = new Vector3(0.98f, 0.5f, 0.98f);
                    tile.layer = GroundLayerIndex;

                    Renderer rend = tile.GetComponent<Renderer>();
                    rend.sharedMaterial = ((x + z) & 1) == 0 ? matA : matB;
                }
            }
        }

        private static void CreateStaticObstacle(Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject obs = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obs.name = "Obstacle";
            obs.tag = ObstacleTagName;
            obs.transform.SetParent(parent, false);
            obs.transform.localPosition = localPos;
            obs.transform.localScale = scale;
            BoxCollider col = obs.GetComponent<BoxCollider>();
            col.isTrigger = true;
            // 略微内缩碰撞盒，实现“擦边不冤死”的宽容跑酷判定
            col.size = new Vector3(0.84f, 0.88f, 0.84f);
            obs.GetComponent<Renderer>().sharedMaterial = mat;
            obs.AddComponent<ObstacleHazard>();
        }

        private static void CreateMovingObstacle(Transform parent, Vector3 localPos, Vector3 scale, Material mat, float dist, float speed, float phase)
        {
            GameObject obs = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obs.name = "MovingObstacle";
            obs.tag = ObstacleTagName;
            obs.transform.SetParent(parent, false);
            obs.transform.localPosition = localPos;
            obs.transform.localScale = scale;
            BoxCollider col = obs.GetComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(0.84f, 0.88f, 0.84f);
            obs.GetComponent<Renderer>().sharedMaterial = mat;

            ObstacleHazard hazard = obs.AddComponent<ObstacleHazard>();
            SerializedObject so = new SerializedObject(hazard);
            so.FindProperty("isMoving").boolValue = true;
            so.FindProperty("moveDistance").floatValue = dist;
            so.FindProperty("moveSpeed").floatValue = speed;
            so.FindProperty("phaseOffset").floatValue = phase;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateJumpPad(Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pad.name = "JumpPad";
            pad.transform.SetParent(parent, false);
            pad.transform.localPosition = localPos;
            pad.transform.localScale = scale;
            pad.GetComponent<Collider>().isTrigger = true;
            pad.GetComponent<Renderer>().sharedMaterial = mat;
            pad.AddComponent<JumpPad>();
        }

        private static void CreateFragileTile(Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tile.name = "FragileTile";
            tile.layer = GroundLayerIndex;
            tile.transform.SetParent(parent, false);
            tile.transform.localPosition = localPos;
            tile.transform.localScale = scale;
            tile.GetComponent<Renderer>().sharedMaterial = mat;
            tile.AddComponent<FallingTile>();
        }

        private static void CreateGem(Transform parent, Vector3 localPos, Material mat)
        {
            GameObject gem = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gem.name = "Gem";
            gem.transform.SetParent(parent, false);
            gem.transform.localPosition = localPos;
            gem.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
            gem.transform.localScale = new Vector3(0.42f, 0.42f, 0.42f);

            BoxCollider col = gem.GetComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(1.5f, 1.5f, 1.5f);

            gem.GetComponent<Renderer>().sharedMaterial = mat;
            gem.AddComponent<CollectibleGem>();
        }

        private static TrackChunk SaveChunkPrefab(GameObject root, string assetPath)
        {
            GameObject prefabObj = PrefabUtility.SaveAsPrefabAsset(root, assetPath);
            Object.DestroyImmediate(root);
            return prefabObj.GetComponent<TrackChunk>();
        }

        // ==================== 主场景装配 ====================

        private static void BuildMainScene(
            Material matBall,
            Material matTrail,
            Material matObstacle,
            TrackChunk safeChunk,
            List<TrackChunk> obstacleChunks)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. 环境灯光与天空雾效
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 28f;
            RenderSettings.fogEndDistance = 70f;
            RenderSettings.fogColor = new Color(0.09f, 0.16f, 0.34f);
            RenderSettings.ambientLight = new Color(0.48f, 0.56f, 0.72f);

            GameObject lightGo = new GameObject("Directional Light");
            Light dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.intensity = 1.15f;
            dirLight.color = new Color(1.0f, 0.96f, 0.90f);
            dirLight.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            // 2. 玩家球体（逻辑根节点 + 视觉自转球 + 拖尾 + 碎裂粒子）
            GameObject playerGo = new GameObject("PlayerBall");
            playerGo.transform.position = new Vector3(0f, 0.45f, 0f);

            SphereCollider playerCol = playerGo.AddComponent<SphereCollider>();
            playerCol.radius = 0.45f;

            Rigidbody playerRb = playerGo.AddComponent<Rigidbody>();
            playerRb.useGravity = false;
            playerRb.isKinematic = true;
            playerRb.interpolation = RigidbodyInterpolation.Interpolate;

            GameObject visualBall = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            visualBall.name = "VisualMesh";
            Object.DestroyImmediate(visualBall.GetComponent<Collider>());
            visualBall.transform.SetParent(playerGo.transform, false);
            visualBall.transform.localScale = Vector3.one * 0.9f;
            visualBall.GetComponent<Renderer>().sharedMaterial = matBall;

            TrailRenderer trail = playerGo.AddComponent<TrailRenderer>();
            trail.time = 0.35f;
            trail.startWidth = 0.42f;
            trail.endWidth = 0.02f;
            trail.sharedMaterial = matTrail;
            Gradient trailGrad = new Gradient();
            trailGrad.SetKeys(
                new[] { new GradientColorKey(new Color(0.25f, 0.92f, 1.0f), 0f), new GradientColorKey(new Color(0.45f, 0.65f, 1.0f), 1f) },
                new[] { new GradientAlphaKey(0.75f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            trail.colorGradient = trailGrad;

            GameObject crashGo = new GameObject("CrashEffect");
            crashGo.transform.SetParent(playerGo.transform, false);
            ParticleSystem crashPs = crashGo.AddComponent<ParticleSystem>();
            var mainModule = crashPs.main;
            mainModule.playOnAwake = false;
            mainModule.loop = false;
            mainModule.duration = 0.6f;
            mainModule.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
            mainModule.startSpeed = new ParticleSystem.MinMaxCurve(4f, 11f);
            mainModule.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
            mainModule.gravityModifier = 1.6f;
            mainModule.startColor = new Color(0.3f, 0.92f, 1f);
            var emissionModule = crashPs.emission;
            emissionModule.rateOverTime = 0f;
            emissionModule.SetBursts(new[] { new ParticleSystem.Burst(0f, 24) });
            var shapeModule = crashPs.shape;
            shapeModule.shapeType = ParticleSystemShapeType.Sphere;
            shapeModule.radius = 0.3f;
            ParticleSystemRenderer psRenderer = crashGo.GetComponent<ParticleSystemRenderer>();
            psRenderer.sharedMaterial = matTrail;

            PlayerController playerCtrl = playerGo.AddComponent<PlayerController>();
            SerializedObject playerSo = new SerializedObject(playerCtrl);
            playerSo.FindProperty("groundLayer").intValue = 1 << GroundLayerIndex;
            playerSo.FindProperty("visualMesh").objectReferenceValue = visualBall.transform;
            playerSo.FindProperty("trailRenderer").objectReferenceValue = trail;
            playerSo.FindProperty("crashEffect").objectReferenceValue = crashPs;
            playerSo.ApplyModifiedPropertiesWithoutUndo();

            // 3. 主摄像机
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.09f, 0.16f, 0.34f);
            cam.fieldOfView = 58f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 120f;
            camGo.AddComponent<AudioListener>();

            CameraFollow camFollow = camGo.AddComponent<CameraFollow>();
            SerializedObject camSo = new SerializedObject(camFollow);
            camSo.FindProperty("target").objectReferenceValue = playerGo.transform;
            camSo.ApplyModifiedPropertiesWithoutUndo();

            // 4. 动态赛道生成器
            GameObject trackGenGo = new GameObject("TrackGenerator");
            TrackGenerator trackGen = trackGenGo.AddComponent<TrackGenerator>();
            SerializedObject trackSo = new SerializedObject(trackGen);
            trackSo.FindProperty("player").objectReferenceValue = playerGo.transform;
            trackSo.FindProperty("safeStartChunkPrefab").objectReferenceValue = safeChunk;
            SerializedProperty listProp = trackSo.FindProperty("obstacleChunkPrefabs");
            listProp.ClearArray();
            for (int i = 0; i < obstacleChunks.Count; i++)
            {
                listProp.InsertArrayElementAtIndex(i);
                listProp.GetArrayElementAtIndex(i).objectReferenceValue = obstacleChunks[i];
            }
            trackSo.ApplyModifiedPropertiesWithoutUndo();

            // 5. 程序化音效器
            GameObject audioGo = new GameObject("SimpleSynthAudio");
            audioGo.AddComponent<SimpleSynthAudio>();

            // 6. UI 画布与游戏管理器
            BuildUIAndGameManager(playerCtrl, trackGen, camFollow, cam);

            string scenePath = "Assets/Scenes/MainGame.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
        }

        private static void BuildUIAndGameManager(
            PlayerController playerCtrl,
            TrackGenerator trackGen,
            CameraFollow camFollow,
            Camera mainCam)
        {
            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                          ?? Resources.GetBuiltinResource<Font>("Arial.ttf");

            GameObject canvasGo = new GameObject("Canvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            GameObject eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();
            eventSystemGo.AddComponent<StandaloneInputModule>();

            // 顶部 HUD
            Text distanceText = CreateText(canvasGo.transform, "DistanceText", "距离 0 m", uiFont, 38, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -26f), new Vector2(360f, 60f), Color.white);
            Text gemText = CreateText(canvasGo.transform, "GemText", "钻石 0", uiFont, 34, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -78f), new Vector2(360f, 50f), new Color(0.42f, 1f, 0.88f));
            Text speedText = CreateText(canvasGo.transform, "SpeedText", "速度 11.0", uiFont, 30, TextAnchor.UpperRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -26f), new Vector2(320f, 50f), new Color(0.85f, 0.92f, 1f));
            Text bestText = CreateText(canvasGo.transform, "BestText", "最高 0 m", uiFont, 30, TextAnchor.UpperRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -74f), new Vector2(320f, 50f), new Color(1f, 0.86f, 0.35f));

            CreateText(canvasGo.transform, "ControlsHint", "操作：A / D 或 鼠标按住左右拖动控制方向  |  空格跳跃  |  R 重开", uiFont, 24, TextAnchor.LowerCenter,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(1100f, 44f), new Color(1f, 1f, 1f, 0.72f));

            // 开始界面
            GameObject startPanel = CreatePanel(canvasGo.transform, "StartPanel", new Color(0.04f, 0.08f, 0.18f, 0.74f));
            CreateText(startPanel.transform, "TitleText", "ROLLING SKY MINI", uiFont, 76, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 130f), new Vector2(960f, 120f), new Color(0.35f, 0.95f, 1f));
            CreateText(startPanel.transform, "SubTitleText", "3D 极简跑酷练手版 · 自动前进 / 鼠标滑球 & A D 横移 / 空格跳跃", uiFont, 30, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 35f), new Vector2(1050f, 60f), Color.white);
            Button startBtn = CreateButton(startPanel.transform, "StartButton", "开始滚动 (Space)", uiFont,
                new Vector2(0f, -95f), new Vector2(360f, 84f), new Color(0.14f, 0.72f, 0.96f));

            // 结算界面
            GameObject gameOverPanel = CreatePanel(canvasGo.transform, "GameOverPanel", new Color(0.06f, 0.04f, 0.12f, 0.80f));
            CreateText(gameOverPanel.transform, "GameOverTitle", "挑战结束", uiFont, 68, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 145f), new Vector2(600f, 100f), new Color(1f, 0.36f, 0.44f));
            Text summaryText = CreateText(gameOverPanel.transform, "SummaryText", "前进距离：0 m    收集钻石：0", uiFont, 36, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(900f, 150f), Color.white);
            Button restartBtn = CreateButton(gameOverPanel.transform, "RestartButton", "再来一局 (R / Space)", uiFont,
                new Vector2(0f, -125f), new Vector2(380f, 84f), new Color(0.20f, 0.78f, 0.56f));
            gameOverPanel.SetActive(false);

            // GameManager
            GameObject gmGo = new GameObject("GameManager");
            GameManager gm = gmGo.AddComponent<GameManager>();
            SerializedObject gmSo = new SerializedObject(gm);
            gmSo.FindProperty("player").objectReferenceValue = playerCtrl;
            gmSo.FindProperty("trackGenerator").objectReferenceValue = trackGen;
            gmSo.FindProperty("cameraFollow").objectReferenceValue = camFollow;
            gmSo.FindProperty("mainCamera").objectReferenceValue = mainCam;
            gmSo.FindProperty("distanceText").objectReferenceValue = distanceText;
            gmSo.FindProperty("gemText").objectReferenceValue = gemText;
            gmSo.FindProperty("speedText").objectReferenceValue = speedText;
            gmSo.FindProperty("bestText").objectReferenceValue = bestText;
            gmSo.FindProperty("startPanel").objectReferenceValue = startPanel;
            gmSo.FindProperty("startButton").objectReferenceValue = startBtn;
            gmSo.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanel;
            gmSo.FindProperty("gameOverSummaryText").objectReferenceValue = summaryText;
            gmSo.FindProperty("restartButton").objectReferenceValue = restartBtn;
            gmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CreatePanel(Transform parent, string name, Color bgColor)
        {
            GameObject panel = new GameObject(name);
            panel.transform.SetParent(parent, false);
            RectTransform rt = panel.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image img = panel.AddComponent<Image>();
            img.color = bgColor;
            return panel;
        }

        private static Text CreateText(
            Transform parent,
            string name,
            string content,
            Font font,
            int fontSize,
            TextAnchor alignment,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPos,
            Vector2 size,
            Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = anchorMin;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Text txt = go.AddComponent<Text>();
            txt.text = content;
            txt.font = font;
            txt.fontSize = fontSize;
            txt.alignment = alignment;
            txt.color = color;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;

            Shadow shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.55f);
            shadow.effectDistance = new Vector2(2f, -2f);
            return txt;
        }

        private static Button CreateButton(
            Transform parent,
            string name,
            string label,
            Font font,
            Vector2 anchoredPos,
            Vector2 size,
            Color bgColor)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            img.color = bgColor;

            Button btn = go.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.highlightedColor = bgColor * 1.15f;
            cb.pressedColor = bgColor * 0.85f;
            btn.colors = cb;

            Text labelText = CreateText(go.transform, "Text", label, font, 32, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size, Color.white);
            labelText.raycastTarget = false;
            return btn;
        }
    }
}
