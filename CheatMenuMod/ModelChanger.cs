using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace VideUnDesertCheatMenu
{
    public enum CustomModelKind
    {
        Original,
        TungTungSahur,
        Sonic,
        AmongUs,
        Steve,
        Creeper,
        GoldStatue,
        CustomObj
    }

    public static class ModelChanger
    {
        private const string ModelRootName = "CheatMenu_CustomModelRoot";

        private static readonly Color[] AmongUsColors =
        {
            new Color(0.85f, 0.14f, 0.14f),
            new Color(0.15f, 0.72f, 0.90f),
            new Color(0.16f, 0.76f, 0.30f),
            new Color(0.92f, 0.78f, 0.16f),
            new Color(0.86f, 0.30f, 0.72f),
            new Color(0.55f, 0.24f, 0.85f),
            new Color(0.95f, 0.48f, 0.12f)
        };

        private static int colorCounter;
        private static readonly Dictionary<Transform, List<Renderer>> hiddenRenderers = new Dictionary<Transform, List<Renderer>>();
        private static readonly Dictionary<Color32, Material> materialCache = new Dictionary<Color32, Material>();
        private static Material cachedBaseUrpMaterial;
        private static Mesh cachedObjMesh;
        private static string cachedObjPath;

        public static string ModelsFolderPath => Path.Combine(BepInEx.Paths.PluginPath, "models");

        public static string[] ListAvailableObjFiles()
        {
            try
            {
                if (!Directory.Exists(ModelsFolderPath)) Directory.CreateDirectory(ModelsFolderPath);
                return Directory.GetFiles(ModelsFolderPath, "*.obj");
            }
            catch
            {
                return Array.Empty<string>();
            }
        }

        private static Material GetBaseUrpMaterial()
        {
            if (cachedBaseUrpMaterial != null && cachedBaseUrpMaterial.shader != null && cachedBaseUrpMaterial.shader.isSupported)
            {
                return cachedBaseUrpMaterial;
            }

            // 1. Materiau par defaut du pipeline URP actif
            var rp = GraphicsSettings.currentRenderPipeline ?? GraphicsSettings.defaultRenderPipeline;
            if (rp != null)
            {
                if (rp.defaultMaterial != null && rp.defaultMaterial.shader != null && rp.defaultMaterial.shader.isSupported)
                {
                    cachedBaseUrpMaterial = new Material(rp.defaultMaterial) { hideFlags = HideFlags.HideAndDontSave };
                    return cachedBaseUrpMaterial;
                }
                if (rp.defaultShader != null && rp.defaultShader.isSupported)
                {
                    cachedBaseUrpMaterial = new Material(rp.defaultShader) { hideFlags = HideFlags.HideAndDontSave };
                    return cachedBaseUrpMaterial;
                }
            }

            // 2. Recherche directe des shaders URP compiles
            foreach (string shaderName in new[]
            {
                "Universal Render Pipeline/Lit",
                "Universal Render Pipeline/Simple Lit",
                "Universal Render Pipeline/Unlit"
            })
            {
                var sh = Shader.Find(shaderName);
                if (sh != null && sh.isSupported)
                {
                    cachedBaseUrpMaterial = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
                    return cachedBaseUrpMaterial;
                }
            }

            // 3. Dernier recours : copier un shader valide d'un MeshRenderer deja present dans la scene
            foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>())
            {
                if (r != null && r.sharedMaterial != null && r.sharedMaterial.shader != null && r.sharedMaterial.shader.isSupported)
                {
                    string sn = r.sharedMaterial.shader.name;
                    if (sn.Contains("Lit") || sn.Contains("Universal"))
                    {
                        cachedBaseUrpMaterial = new Material(r.sharedMaterial.shader) { hideFlags = HideFlags.HideAndDontSave };
                        return cachedBaseUrpMaterial;
                    }
                }
            }

            return null;
        }

        public static Material GetColorMaterial(Color color, bool metallic = false)
        {
            Color32 key = color;
            if (metallic) key.a = 200; // distingue les materiaux metalliques dans le cache
            if (materialCache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            var baseMat = GetBaseUrpMaterial();
            Material mat = baseMat != null
                ? new Material(baseMat) { hideFlags = HideFlags.HideAndDontSave }
                : new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };

            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", Texture2D.whiteTexture);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", Texture2D.whiteTexture);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            mat.color = color;

            if (metallic)
            {
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.9f);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.85f);
            }
            else
            {
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.05f);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.25f);
            }

            materialCache[key] = mat;
            return mat;
        }

        public static void ApplyColorToPrimitive(GameObject go, Color color, bool metallic = false)
        {
            if (go == null) return;
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = GetColorMaterial(color, metallic);
        }

        public static void ApplyModel(Transform target, CustomModelKind kind, string objPath = null)
        {
            if (target == null) return;

            RestoreOriginal(target);
            if (kind == CustomModelKind.Original) return;

            var hidden = new List<Renderer>();
            foreach (var r in target.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                if (r.enabled)
                {
                    r.enabled = false;
                    hidden.Add(r);
                }
            }
            hiddenRenderers[target] = hidden;

            var root = new GameObject(ModelRootName);
            root.transform.SetParent(target, false);
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;

            switch (kind)
            {
                case CustomModelKind.TungTungSahur: BuildTungTungSahur(root.transform); break;
                case CustomModelKind.Sonic: BuildSonic(root.transform); break;
                case CustomModelKind.AmongUs: BuildAmongUs(root.transform); break;
                case CustomModelKind.Steve: BuildSteve(root.transform); break;
                case CustomModelKind.Creeper: BuildCreeper(root.transform); break;
                case CustomModelKind.GoldStatue: BuildGoldStatue(root.transform); break;
                case CustomModelKind.CustomObj: BuildCustomObj(root.transform, objPath); break;
            }
        }

        public static void RestoreOriginal(Transform target)
        {
            if (target == null) return;

            var existing = target.Find(ModelRootName);
            if (existing != null) UnityEngine.Object.Destroy(existing.gameObject);

            if (hiddenRenderers.TryGetValue(target, out var list))
            {
                foreach (var r in list)
                {
                    if (r != null) r.enabled = true;
                }
                hiddenRenderers.Remove(target);
            }
        }

        // ==================== CONSTRUCTEURS 3D ====================

        private static void BuildTungTungSahur(Transform root)
        {
            Color wood = new Color(0.56f, 0.34f, 0.18f);
            Color darkWood = new Color(0.38f, 0.22f, 0.11f);
            Color batWood = new Color(0.76f, 0.56f, 0.32f);

            Part(PrimitiveType.Cylinder, root, new Vector3(0f, 1.15f, 0f), new Vector3(0.58f, 0.72f, 0.54f), wood);
            Part(PrimitiveType.Cylinder, root, new Vector3(-0.16f, 0.28f, 0f), new Vector3(0.11f, 0.28f, 0.11f), darkWood);
            Part(PrimitiveType.Cylinder, root, new Vector3(0.16f, 0.28f, 0f), new Vector3(0.11f, 0.28f, 0.11f), darkWood);

            Part(PrimitiveType.Sphere, root, new Vector3(-0.14f, 1.44f, 0.25f), new Vector3(0.18f, 0.20f, 0.10f), Color.white);
            Part(PrimitiveType.Sphere, root, new Vector3(0.14f, 1.44f, 0.25f), new Vector3(0.18f, 0.20f, 0.10f), Color.white);
            Part(PrimitiveType.Sphere, root, new Vector3(-0.14f, 1.44f, 0.29f), new Vector3(0.08f, 0.09f, 0.06f), Color.black);
            Part(PrimitiveType.Sphere, root, new Vector3(0.14f, 1.44f, 0.29f), new Vector3(0.08f, 0.09f, 0.06f), Color.black);

            Part(PrimitiveType.Cube, root, new Vector3(-0.14f, 1.56f, 0.26f), new Vector3(0.18f, 0.035f, 0.05f), darkWood, new Vector3(0f, 0f, -12f));
            Part(PrimitiveType.Cube, root, new Vector3(0.14f, 1.56f, 0.26f), new Vector3(0.18f, 0.035f, 0.05f), darkWood, new Vector3(0f, 0f, 12f));
            Part(PrimitiveType.Cube, root, new Vector3(0f, 1.18f, 0.27f), new Vector3(0.24f, 0.06f, 0.05f), new Color(0.15f, 0.06f, 0.04f));

            Part(PrimitiveType.Cylinder, root, new Vector3(-0.38f, 1.10f, 0.06f), new Vector3(0.09f, 0.30f, 0.09f), darkWood, new Vector3(15f, 0f, 25f));
            Part(PrimitiveType.Cylinder, root, new Vector3(0.38f, 1.12f, 0.12f), new Vector3(0.09f, 0.30f, 0.09f), darkWood, new Vector3(-35f, 0f, -20f));
            Part(PrimitiveType.Cylinder, root, new Vector3(0.48f, 1.42f, 0.34f), new Vector3(0.11f, 0.52f, 0.11f), batWood, new Vector3(28f, 0f, -15f));
        }

        private static void BuildSonic(Transform root)
        {
            Color blue = new Color(0.08f, 0.36f, 0.92f);
            Color tan = new Color(0.94f, 0.78f, 0.60f);
            Color red = new Color(0.88f, 0.12f, 0.14f);

            Part(PrimitiveType.Cube, root, new Vector3(-0.16f, 0.10f, 0.06f), new Vector3(0.22f, 0.18f, 0.36f), red);
            Part(PrimitiveType.Cube, root, new Vector3(0.16f, 0.10f, 0.06f), new Vector3(0.22f, 0.18f, 0.36f), red);
            Part(PrimitiveType.Cube, root, new Vector3(-0.16f, 0.11f, 0.07f), new Vector3(0.23f, 0.05f, 0.10f), Color.white);
            Part(PrimitiveType.Cube, root, new Vector3(0.16f, 0.11f, 0.07f), new Vector3(0.23f, 0.05f, 0.10f), Color.white);

            Part(PrimitiveType.Cylinder, root, new Vector3(-0.15f, 0.42f, 0f), new Vector3(0.11f, 0.26f, 0.11f), blue);
            Part(PrimitiveType.Cylinder, root, new Vector3(0.15f, 0.42f, 0f), new Vector3(0.11f, 0.26f, 0.11f), blue);
            Part(PrimitiveType.Sphere, root, new Vector3(0f, 0.92f, 0f), new Vector3(0.56f, 0.66f, 0.48f), blue);
            Part(PrimitiveType.Sphere, root, new Vector3(0f, 0.90f, 0.12f), new Vector3(0.38f, 0.48f, 0.32f), tan);

            Part(PrimitiveType.Cylinder, root, new Vector3(-0.36f, 0.92f, 0f), new Vector3(0.10f, 0.26f, 0.10f), tan, new Vector3(0f, 0f, 25f));
            Part(PrimitiveType.Cylinder, root, new Vector3(0.36f, 0.92f, 0f), new Vector3(0.10f, 0.26f, 0.10f), tan, new Vector3(0f, 0f, -25f));
            Part(PrimitiveType.Sphere, root, new Vector3(-0.46f, 0.70f, 0.06f), new Vector3(0.20f, 0.20f, 0.20f), Color.white);
            Part(PrimitiveType.Sphere, root, new Vector3(0.46f, 0.70f, 0.06f), new Vector3(0.20f, 0.20f, 0.20f), Color.white);

            Part(PrimitiveType.Sphere, root, new Vector3(0f, 1.54f, 0f), new Vector3(0.68f, 0.66f, 0.66f), blue);
            Part(PrimitiveType.Sphere, root, new Vector3(0f, 1.44f, 0.24f), new Vector3(0.44f, 0.28f, 0.28f), tan);
            Part(PrimitiveType.Sphere, root, new Vector3(0f, 1.48f, 0.40f), new Vector3(0.09f, 0.08f, 0.10f), Color.black);
            Part(PrimitiveType.Sphere, root, new Vector3(-0.11f, 1.60f, 0.26f), new Vector3(0.20f, 0.26f, 0.14f), Color.white);
            Part(PrimitiveType.Sphere, root, new Vector3(0.11f, 1.60f, 0.26f), new Vector3(0.20f, 0.26f, 0.14f), Color.white);
            Part(PrimitiveType.Sphere, root, new Vector3(-0.10f, 1.60f, 0.32f), new Vector3(0.09f, 0.14f, 0.06f), new Color(0.1f, 0.7f, 0.2f));
            Part(PrimitiveType.Sphere, root, new Vector3(0.10f, 1.60f, 0.32f), new Vector3(0.09f, 0.14f, 0.06f), new Color(0.1f, 0.7f, 0.2f));

            Part(PrimitiveType.Capsule, root, new Vector3(0f, 1.72f, -0.32f), new Vector3(0.26f, 0.38f, 0.26f), blue, new Vector3(-62f, 0f, 0f));
            Part(PrimitiveType.Capsule, root, new Vector3(0f, 1.50f, -0.36f), new Vector3(0.24f, 0.34f, 0.24f), blue, new Vector3(-82f, 0f, 0f));
            Part(PrimitiveType.Capsule, root, new Vector3(0f, 1.28f, -0.30f), new Vector3(0.20f, 0.28f, 0.20f), blue, new Vector3(-102f, 0f, 0f));
            Part(PrimitiveType.Cube, root, new Vector3(-0.22f, 1.86f, 0f), new Vector3(0.14f, 0.22f, 0.10f), blue, new Vector3(0f, 0f, 18f));
            Part(PrimitiveType.Cube, root, new Vector3(0.22f, 1.86f, 0f), new Vector3(0.14f, 0.22f, 0.10f), blue, new Vector3(0f, 0f, -18f));
        }

        private static void BuildAmongUs(Transform root)
        {
            Color suit = AmongUsColors[colorCounter++ % AmongUsColors.Length];
            Color visor = new Color(0.58f, 0.88f, 0.98f);

            Part(PrimitiveType.Capsule, root, new Vector3(-0.18f, 0.28f, 0f), new Vector3(0.26f, 0.28f, 0.26f), suit);
            Part(PrimitiveType.Capsule, root, new Vector3(0.18f, 0.28f, 0f), new Vector3(0.26f, 0.28f, 0.26f), suit);
            Part(PrimitiveType.Capsule, root, new Vector3(0f, 1.02f, 0f), new Vector3(0.76f, 0.68f, 0.68f), suit);
            Part(PrimitiveType.Cube, root, new Vector3(0f, 1.00f, -0.36f), new Vector3(0.46f, 0.68f, 0.26f), suit * 0.85f);
            Part(PrimitiveType.Capsule, root, new Vector3(0f, 1.22f, 0.28f), new Vector3(0.52f, 0.26f, 0.28f), visor, new Vector3(0f, 0f, 90f));
        }

        private static void BuildSteve(Transform root)
        {
            Color skin = new Color(0.82f, 0.64f, 0.48f);
            Color shirt = new Color(0.08f, 0.66f, 0.74f);
            Color pants = new Color(0.18f, 0.22f, 0.56f);
            Color hair = new Color(0.26f, 0.16f, 0.08f);

            Part(PrimitiveType.Cube, root, new Vector3(-0.14f, 0.38f, 0f), new Vector3(0.24f, 0.76f, 0.24f), pants);
            Part(PrimitiveType.Cube, root, new Vector3(0.14f, 0.38f, 0f), new Vector3(0.24f, 0.76f, 0.24f), pants);
            Part(PrimitiveType.Cube, root, new Vector3(0f, 1.14f, 0f), new Vector3(0.54f, 0.76f, 0.28f), shirt);
            Part(PrimitiveType.Cube, root, new Vector3(-0.39f, 1.14f, 0f), new Vector3(0.22f, 0.74f, 0.22f), skin);
            Part(PrimitiveType.Cube, root, new Vector3(0.39f, 1.14f, 0f), new Vector3(0.22f, 0.74f, 0.22f), skin);
            Part(PrimitiveType.Cube, root, new Vector3(0f, 1.76f, 0f), new Vector3(0.50f, 0.50f, 0.50f), skin);
            Part(PrimitiveType.Cube, root, new Vector3(0f, 1.96f, 0f), new Vector3(0.52f, 0.14f, 0.52f), hair);
            Part(PrimitiveType.Cube, root, new Vector3(-0.12f, 1.78f, 0.24f), new Vector3(0.12f, 0.07f, 0.05f), Color.white);
            Part(PrimitiveType.Cube, root, new Vector3(0.12f, 1.78f, 0.24f), new Vector3(0.12f, 0.07f, 0.05f), Color.white);
            Part(PrimitiveType.Cube, root, new Vector3(-0.10f, 1.78f, 0.25f), new Vector3(0.06f, 0.07f, 0.05f), new Color(0.24f, 0.22f, 0.65f));
            Part(PrimitiveType.Cube, root, new Vector3(0.10f, 1.78f, 0.25f), new Vector3(0.06f, 0.07f, 0.05f), new Color(0.24f, 0.22f, 0.65f));
        }

        private static void BuildCreeper(Transform root)
        {
            Color green = new Color(0.22f, 0.68f, 0.20f);
            Part(PrimitiveType.Cube, root, new Vector3(-0.16f, 0.22f, 0.16f), new Vector3(0.22f, 0.44f, 0.22f), green);
            Part(PrimitiveType.Cube, root, new Vector3(0.16f, 0.22f, 0.16f), new Vector3(0.22f, 0.44f, 0.22f), green);
            Part(PrimitiveType.Cube, root, new Vector3(-0.16f, 0.22f, -0.16f), new Vector3(0.22f, 0.44f, 0.22f), green);
            Part(PrimitiveType.Cube, root, new Vector3(0.16f, 0.22f, -0.16f), new Vector3(0.22f, 0.44f, 0.22f), green);
            Part(PrimitiveType.Cube, root, new Vector3(0f, 0.96f, 0f), new Vector3(0.46f, 1.06f, 0.30f), green);
            Part(PrimitiveType.Cube, root, new Vector3(0f, 1.72f, 0f), new Vector3(0.54f, 0.54f, 0.54f), green);

            Part(PrimitiveType.Cube, root, new Vector3(-0.12f, 1.80f, 0.26f), new Vector3(0.12f, 0.12f, 0.04f), Color.black);
            Part(PrimitiveType.Cube, root, new Vector3(0.12f, 1.80f, 0.26f), new Vector3(0.12f, 0.12f, 0.04f), Color.black);
            Part(PrimitiveType.Cube, root, new Vector3(0f, 1.66f, 0.26f), new Vector3(0.14f, 0.14f, 0.04f), Color.black);
            Part(PrimitiveType.Cube, root, new Vector3(-0.10f, 1.56f, 0.26f), new Vector3(0.08f, 0.14f, 0.04f), Color.black);
            Part(PrimitiveType.Cube, root, new Vector3(0.10f, 1.56f, 0.26f), new Vector3(0.08f, 0.14f, 0.04f), Color.black);
        }

        private static void BuildGoldStatue(Transform root)
        {
            Color gold = new Color(0.95f, 0.76f, 0.22f);
            Part(PrimitiveType.Capsule, root, new Vector3(0f, 0.95f, 0f), new Vector3(0.60f, 0.75f, 0.60f), gold, null, true);
            Part(PrimitiveType.Sphere, root, new Vector3(0f, 1.78f, 0f), new Vector3(0.46f, 0.46f, 0.46f), gold, null, true);
        }

        private static void BuildCustomObj(Transform root, string objPath)
        {
            if (string.IsNullOrEmpty(objPath) || !File.Exists(objPath))
            {
                BuildGoldStatue(root);
                return;
            }

            if (cachedObjMesh == null || cachedObjPath != objPath)
            {
                cachedObjMesh = LoadNormalizedObjMesh(objPath, 1.9f);
                cachedObjPath = objPath;
            }

            if (cachedObjMesh == null)
            {
                BuildGoldStatue(root);
                return;
            }

            var go = new GameObject("CustomObjMesh");
            go.transform.SetParent(root, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = cachedObjMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = GetColorMaterial(new Color(0.90f, 0.86f, 0.78f));
        }

        private static GameObject Part(
            PrimitiveType type,
            Transform parent,
            Vector3 localPos,
            Vector3 localScale,
            Color color,
            Vector3? localEuler = null,
            bool metallic = false)
        {
            var go = GameObject.CreatePrimitive(type);
            var col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (localEuler.HasValue) go.transform.localEulerAngles = localEuler.Value;
            ApplyColorToPrimitive(go, color, metallic);
            return go;
        }

        // Parseur .OBJ leger avec auto-recentrage et mise a l'echelle (~1.9m de haut)
        private static Mesh LoadNormalizedObjMesh(string path, float targetHeight)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();

            foreach (string rawLine in File.ReadLines(path))
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                string[] parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 4 && parts[0] == "v")
                {
                    if (float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) &&
                        float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float y) &&
                        float.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float z))
                    {
                        verts.Add(new Vector3(x, y, z));
                    }
                }
                else if (parts.Length >= 4 && parts[0] == "f")
                {
                    var faceIdx = new List<int>(parts.Length - 1);
                    for (int i = 1; i < parts.Length; i++)
                    {
                        string tok = parts[i].Split('/')[0];
                        if (int.TryParse(tok, out int idx))
                        {
                            int zeroIdx = idx > 0 ? idx - 1 : verts.Count + idx;
                            if (zeroIdx >= 0 && zeroIdx < verts.Count) faceIdx.Add(zeroIdx);
                        }
                    }
                    for (int i = 1; i + 1 < faceIdx.Count; i++)
                    {
                        tris.Add(faceIdx[0]);
                        tris.Add(faceIdx[i]);
                        tris.Add(faceIdx[i + 1]);
                    }
                }
            }

            if (verts.Count == 0 || tris.Count == 0) return null;

            // Normalise la taille et pose les pieds a y = 0
            Vector3 min = verts[0];
            Vector3 max = verts[0];
            for (int i = 1; i < verts.Count; i++)
            {
                min = Vector3.Min(min, verts[i]);
                max = Vector3.Max(max, verts[i]);
            }
            Vector3 size = max - min;
            float maxDim = Mathf.Max(0.0001f, Mathf.Max(size.x, Mathf.Max(size.y, size.z)));
            float scale = targetHeight / maxDim;
            Vector3 centerXZ = new Vector3((min.x + max.x) * 0.5f, min.y, (min.z + max.z) * 0.5f);

            for (int i = 0; i < verts.Count; i++)
            {
                verts[i] = (verts[i] - centerXZ) * scale;
            }

            var mesh = new Mesh
            {
                indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16
            };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
