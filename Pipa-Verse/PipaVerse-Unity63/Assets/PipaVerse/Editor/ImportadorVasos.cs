using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace PipaVerse.Editor
{
    /// <summary>
    /// Vasos de terracota com plantas do manifesto da cidade. As malhas de folhagem
    /// são volumes 3D produzidos no Blender, sem cartões alpha sobrepostos.
    /// O gerador da cidade (Blockout.ts) exporta as posições em "vasos" no
    /// manifesto; aqui criamos 3 modelos (folhagem, palmeirinha, arbusto) e
    /// espalhamos. A folhagem vem de malhas 3D sem cartões alpha.
    /// </summary>
    public static class ImportadorVasos
    {
        const string Pasta = "Assets/PipaVerse/Cenario/vasos";
        const string Manifesto = "Assets/PipaVerse/Mundo/reelo_city.json";

        [MenuItem("Pipa Verse/Colocar vasos de planta")]
        public static void Colocar()
        {
            var m = JObject.Parse(File.ReadAllText(Manifesto));
            if (!(m["vasos"] is JArray lista)) { Debug.LogWarning("Manifesto sem vasos"); return; }
            var prefabs = CriarPrefabs();
            var velho = GameObject.Find("Vasos");
            if (velho != null) Object.DestroyImmediate(velho);
            var raiz = new GameObject("Vasos") { isStatic = true };
            var rnd = new System.Random(77);
            int n = 0;
            foreach (JObject v in lista)
            {
                int tipo = Mathf.Clamp((int)v["tipo"], 0, prefabs.Length - 1);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[tipo], raiz.transform);
                // Three.js → Unity: X espelhado (mesma conversão do importador da cidade)
                go.transform.position = new Vector3(-(float)v["x"], (float)v["y"], (float)v["z"]);
                go.transform.rotation = Quaternion.Euler(0f, (float)rnd.NextDouble() * 360f, 0f);
                go.transform.localScale = Vector3.one * (float)v["s"] * 1.4f; // grandes e cheios como na referência
                if (go.GetComponent<CapsuleCollider>() == null)
                    go.AddComponent<CapsuleCollider>().radius = 0.36f;
                var col = go.GetComponent<CapsuleCollider>();
                col.radius = 0.48f;
                col.center = new Vector3(0f, 0.48f, 0f);
                col.height = 0.96f;
                col.direction = 1;
                foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
                n++;
            }
            Debug.Log($"Vasos de planta: {n}");
        }

        // ------------------------------------------------------------ modelos
        static Mesh MalhaBlender(string nome, string cache)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/PipaVerse/Resources/Visuals/{nome}.fbx");
            var mesh = model != null ? model.GetComponentInChildren<MeshFilter>(true)?.sharedMesh : null;
            if (mesh == null) throw new System.InvalidOperationException($"A malha Blender Resources/Visuals/{nome}.fbx está ausente ou sem MeshFilter.");
            var source = model.GetComponentInChildren<MeshFilter>(true);
            var baked = Object.Instantiate(mesh);
            var matrix = model.transform.worldToLocalMatrix * source.transform.localToWorldMatrix;
            var vertices = baked.vertices;
            for (int i = 0; i < vertices.Length; i++) vertices[i] = matrix.MultiplyPoint3x4(vertices[i]);
            baked.vertices = vertices;
            baked.RecalculateBounds();
            var lift = 0.43f - baked.bounds.min.y;
            for (int i = 0; i < vertices.Length; i++) vertices[i].y += lift;
            baked.vertices = vertices;
            baked.RecalculateNormals();
            return Salvar(baked, cache);
        }

        static GameObject[] CriarPrefabs()
        {
            Directory.CreateDirectory(Pasta);
            var terracota = Material("terracota", Color.white, null, false, new Color(0.76f, 0.38f, 0.17f));
            var terra = Material("terra_vaso", Color.white, null, false, new Color(0.22f, 0.15f, 0.1f));
            var folhaGalho = Material("folhas_galho", Color.white, null, false, new Color(0.12f, 0.32f, 0.11f));
            var folhaCopa = Material("folhas_copa", Color.white, null, false, new Color(0.14f, 0.34f, 0.12f));
            var folhaPalma = Material("folhas_palma", Color.white, null, false, new Color(0.18f, 0.38f, 0.13f));
            folhaGalho.SetFloat("_Cull", 0f);
            folhaCopa.SetFloat("_Cull", 0f);
            folhaPalma.SetFloat("_Cull", 0f);

            var vaso = Salvar(MalhaVaso(0.2f, 0.29f, 0.48f), "malha_vaso");
            var solo = Salvar(MalhaDisco(0.26f, 0.43f), "malha_terra");
            var folhagem = MalhaBlender("foliage_bush", "malha_folhagem");
            var palma = MalhaBlender("foliage_palm", "malha_palma");
            var arbusto = MalhaBlender("foliage_shrub", "malha_arbusto");

            return new[]
            {
                Prefab("vaso_folhagem", vaso, solo, terracota, terra, folhagem, folhaGalho),
                Prefab("vaso_palmeirinha", vaso, solo, terracota, terra, palma, folhaPalma),
                Prefab("vaso_arbusto", vaso, solo, terracota, terra, arbusto, folhaCopa),
            };
        }

        static GameObject Prefab(string nome, Mesh vaso, Mesh solo, Material mv, Material ms, Mesh planta, Material mp)
        {
            var go = new GameObject(nome);
            Parte(go, "vaso", vaso, mv, true);
            Parte(go, "terra", solo, ms, false);
            Parte(go, "planta", planta, mp, false);
            var p = PrefabUtility.SaveAsPrefabAsset(go, $"{Pasta}/{nome}.prefab");
            Object.DestroyImmediate(go);
            return p;
        }

        static void Parte(GameObject pai, string nome, Mesh malha, Material mat, bool sombra)
        {
            var go = new GameObject(nome);
            go.transform.SetParent(pai.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = malha;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        static Texture2D Tex(string nome)
        {
            var path = $"{Pasta}/{nome}.png";
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (t != null)
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                if (!imp.alphaIsTransparency || imp.maxTextureSize != 1024)
                {
                    imp.alphaIsTransparency = true;
                    imp.maxTextureSize = 1024;
                    imp.mipMapsPreserveCoverage = true;
                    imp.alphaTestReferenceValue = 0.5f;
                    imp.SaveAndReimport();
                }
            }
            return t;
        }

        static Material Material(string nome, Color tint, Texture2D tex, bool recorte, Color cor)
        {
            var path = $"{Pasta}/{nome}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", tex != null ? tint : cor);
            mat.SetTexture("_BaseMap", tex);
            if (!recorte)
            {
                mat.SetFloat("_AlphaClip", 0f);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry;
            }
            mat.SetFloat("_Smoothness", recorte ? 0.25f : 0.15f);
            mat.SetFloat("_EnvironmentReflections", 0f);
            mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            if (recorte)
            {
                mat.SetFloat("_AlphaClip", 1f);
                mat.SetFloat("_Cutoff", 0.5f);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.SetFloat("_Cull", 0f); // folha dos dois lados
                mat.doubleSidedGI = true;
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            }
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Mesh Salvar(Mesh m, string nome)
        {
            var path = $"{Pasta}/{nome}.asset";
            m.name = nome;
            m.RecalculateBounds();
            var velho = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (velho != null)
            {
                // atualiza no lugar: apagar e recriar quebrava a referência dos prefabs
                EditorUtility.CopySerialized(m, velho);
                velho.name = nome;
                EditorUtility.SetDirty(velho);
                return velho;
            }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        /// <summary>Vaso cônico com borda grossa (terracota).</summary>
        static Mesh MalhaVaso(float rBase, float rTopo, float h)
        {
            const int seg = 16;
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
            // perfil: fundo, parede, borda (saliente), lábio interno
            var perfil = new[]
            {
                new Vector2(0f, 0f), new Vector2(rBase, 0f), new Vector2(rTopo * 0.96f, h * 0.84f),
                new Vector2(rTopo * 1.06f, h * 0.86f), new Vector2(rTopo * 1.06f, h), new Vector2(rTopo * 0.9f, h),
                new Vector2(rTopo * 0.86f, h * 0.9f),
            };
            for (int p = 0; p < perfil.Length; p++)
                for (int i = 0; i <= seg; i++)
                {
                    float a = i * Mathf.PI * 2f / seg;
                    v.Add(new Vector3(Mathf.Cos(a) * perfil[p].x, perfil[p].y, Mathf.Sin(a) * perfil[p].x));
                    uv.Add(new Vector2(i / (float)seg, p / (float)(perfil.Length - 1)));
                }
            for (int p = 0; p < perfil.Length - 1; p++)
                for (int i = 0; i < seg; i++)
                {
                    int a = p * (seg + 1) + i, b = a + seg + 1;
                    t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
            var m = new Mesh();
            m.SetVertices(v); m.SetTriangles(t, 0); m.SetUVs(0, uv);
            m.RecalculateNormals();
            return m;
        }

        static Mesh MalhaDisco(float r, float y)
        {
            const int seg = 12;
            var v = new List<Vector3> { new Vector3(0, y, 0) }; var t = new List<int>();
            for (int i = 0; i <= seg; i++) { float a = i * Mathf.PI * 2f / seg; v.Add(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r)); }
            for (int i = 1; i <= seg; i++) t.AddRange(new[] { 0, i + 1, i });
            var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals();
            return m;
        }

        static void Cartao(List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> n, Vector3 centro, Vector3 dirU, Vector3 dirV, float w, float h)
        {
            int b = v.Count;
            var nrm = Vector3.Cross(dirU, dirV).normalized;
            v.Add(centro - dirU * w / 2); v.Add(centro + dirU * w / 2);
            v.Add(centro + dirU * w / 2 + dirV * h); v.Add(centro - dirU * w / 2 + dirV * h);
            uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1));
            // normal inclinada para cima: iluminação mais macia de folhagem
            var nn = (nrm * 0.4f + Vector3.up * 0.6f).normalized;
            for (int i = 0; i < 4; i++) n.Add(nn);
            t.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
        }

        static Mesh Montar(List<Vector3> v, List<int> t, List<Vector2> uv, List<Vector3> n)
        {
            var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.SetUVs(0, uv); m.SetNormals(n);
            return m;
        }

        /// <summary>Folhagem em estrela: cartões verticais cruzados, levemente abertos.</summary>
        static Mesh MalhaEstrela(int k, float w, float h, float y0, float abre)
        {
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>(); var n = new List<Vector3>();
            for (int i = 0; i < k; i++)
            {
                float a = i * Mathf.PI / k;
                var dirU = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var lado = Vector3.Cross(dirU, Vector3.up) * ((i % 2) == 0 ? abre : -abre);
                Cartao(v, t, uv, n, new Vector3(0, y0 - 0.1f, 0), dirU, (Vector3.up + lado).normalized, w, h);
            }
            return Montar(v, t, uv, n);
        }

        /// <summary>Palmeirinha: folhas em leque saindo do centro e caindo para fora.</summary>
        static Mesh MalhaLeque(int k, float comp, float larg, float y0)
        {
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>(); var n = new List<Vector3>();
            for (int i = 0; i < k; i++)
            {
                float a = i * Mathf.PI * 2f / k;
                var fora = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var dirV = (fora * 0.75f + Vector3.up * (0.9f - 0.12f * (i % 3))).normalized;
                var dirU = Vector3.Cross(Vector3.up, fora).normalized;
                Cartao(v, t, uv, n, new Vector3(0, y0, 0), dirU, dirV, larg, comp);
            }
            return Montar(v, t, uv, n);
        }

        /// <summary>Arbusto redondo: cartões em várias direções formando uma bola.</summary>
        static Mesh MalhaBola(float d, float y0)
        {
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>(); var n = new List<Vector3>();
            var c = new Vector3(0, y0 + d * 0.45f, 0);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 4;
                var dirU = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Cartao(v, t, uv, n, c - Vector3.up * d / 2, dirU, Vector3.up, d, d);
            }
            Cartao(v, t, uv, n, c - new Vector3(0, 0, d / 2), Vector3.right, Vector3.forward, d, d);
            return Montar(v, t, uv, n);
        }
    }
}
