using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse.Editor
{
    /// <summary>
    /// Monta a cena "ReeloCity" a partir do que o jogo Three.js exportou
    /// (Assets/PipaVerse/Mundo/reelo_city.glb + reelo_city.json):
    /// materiais triplanares, colisores da física, pontos do mapa.
    ///
    /// Coordenadas: o exportador escreve em Three.js (mão direita). O glTFast
    /// importa a malha invertendo X; aqui o mesmo é feito com o manifesto.
    /// </summary>
    public static class ImportadorReeloCity
    {
        const string Raiz = "Assets/PipaVerse";
        const string Glb = Raiz + "/Mundo/reelo_city/reelo_city.gltf";
        const string Manifesto = Raiz + "/Mundo/reelo_city.json";
        const string PastaMateriais = Raiz + "/Materiais";
        const string PastaTexturas = Raiz + "/Texturas";
        const string Cena = Raiz + "/Cenas/ReeloCity.unity";

        [MenuItem("Pipa Verse/Importar Reelo City")]
        public static void Importar()
        {
            var manifesto = JObject.Parse(File.ReadAllText(Manifesto));
            PrepararTexturas();

            var cena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var mundo = InstanciarMundo();
            AplicarMateriais(mundo, (JObject)manifesto["materiais"]);
            CriarColisores((JArray)manifesto["colisores"]);
            CriarPontos((JObject)manifesto["pontos"]);
            CriarLuz((JObject)manifesto["iluminacao"]);

            Directory.CreateDirectory(Path.GetDirectoryName(Cena));
            EditorSceneManager.SaveScene(cena, Cena);
            Debug.Log($"Reelo City importada em {Cena}");
        }

        // ------------------------------------------------------------ coordenadas
        public static Vector3 Pos(JToken t) => new Vector3(-(float)t[0], (float)t[1], (float)t[2]);
        public static Quaternion Rot(JToken q) => new Quaternion((float)q[0], -(float)q[1], -(float)q[2], (float)q[3]);
        /// <summary>Guinada do Three.js (rad, 0 = +Z) para Euler Y da Unity.</summary>
        public static float Yaw(float rad) => -rad * Mathf.Rad2Deg;

        // ------------------------------------------------------------ texturas
        /// <summary>Marca normais como normal map e rugosidade como dado linear.</summary>
        static void PrepararTexturas()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { PastaTexturas }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var nome = Path.GetFileNameWithoutExtension(path);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                bool mudou = false;
                if (nome.EndsWith("_normal") && imp.textureType != TextureImporterType.NormalMap)
                {
                    imp.textureType = TextureImporterType.NormalMap;
                    mudou = true;
                }
                if (nome.EndsWith("_rugosidade") && imp.sRGBTexture)
                {
                    imp.sRGBTexture = false;
                    mudou = true;
                }
                if (imp.wrapMode != TextureWrapMode.Repeat || imp.anisoLevel < 8)
                {
                    imp.wrapMode = TextureWrapMode.Repeat;
                    imp.anisoLevel = 8;
                    mudou = true;
                }
                if (mudou) imp.SaveAndReimport();
            }
        }

        // ------------------------------------------------------------ mundo
        static GameObject InstanciarMundo()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Glb);
            if (prefab == null) throw new Exception($"GLB não importado: {Glb} (o pacote glTFast está instalado?)");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = "ReeloCity";
            go.transform.position = Vector3.zero;
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject,
                    StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic |
                    StaticEditorFlags.OccluderStatic | StaticEditorFlags.ContributeGI |
                    StaticEditorFlags.ReflectionProbeStatic);
            return go;
        }

        static void AplicarMateriais(GameObject mundo, JObject materiais)
        {
            Directory.CreateDirectory(PastaMateriais);
            // recria os materiais do cenário a cada importação (mudanças no shader/ajustes valem)
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { PastaMateriais }))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                var n = Path.GetFileNameWithoutExtension(p);
                if (n.StartsWith("tri_") || n.StartsWith("liso_") || n.StartsWith("vidro_")) AssetDatabase.DeleteAsset(p);
            }
            var cache = new Dictionary<string, Material>();
            int trocados = 0, mantidos = 0;
            foreach (var r in mundo.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    var nome = mats[i].name;
                    var spec = materiais[nome] as JObject;
                    if (spec == null)
                    {
                        // o glTFast pode acrescentar sufixos; tenta pelo prefixo
                        foreach (var p in materiais.Properties())
                            if (nome.StartsWith(p.Name)) { spec = (JObject)p.Value; break; }
                    }
                    if (spec == null) { mantidos++; continue; }
                    var tipo = (string)spec["tipo"];
                    if (tipo == "textura" && !TemTextura(mats[i]))
                    {
                        // "textura" sem imagem (ex.: o losango amarelo da Praça do Vento): piso de
                        // concreto pintado na mesma cor, em vez de uma cor chapada
                        spec = new JObject
                        {
                            ["tipo"] = "triplanar", ["cor"] = spec["cor"], ["set"] = "concreto",
                            ["tileMeters"] = 2.5f, ["scale"] = 1f, ["roughness"] = 0.92f, ["normalScale"] = 0.7f,
                            ["floorSwap"] = false, ["floorOffset"] = new JArray(0f, 0f),
                        };
                        tipo = "triplanar";
                        nome = "tri_pintado_" + nome;
                    }
                    if (tipo == "textura" || tipo == "sem_luz") { mantidos++; continue; }
                    if (!cache.TryGetValue(nome, out var mat))
                    {
                        mat = CriarMaterial(nome, spec);
                        cache[nome] = mat;
                    }
                    mats[i] = mat;
                    trocados++;
                }
                r.sharedMaterials = mats;
            }
            Debug.Log($"Materiais: {trocados} trocados, {mantidos} mantidos do GLB");
        }

        static bool TemTextura(Material m)
        {
            foreach (var n in m.GetTexturePropertyNames())
                if (m.GetTexture(n) != null) return true;
            return false;
        }

        static Material CriarMaterial(string nome, JObject spec)
        {
            var path = $"{PastaMateriais}/{nome}.mat";
            var existente = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existente != null) return existente;
            spec = TexturasDrive.Ajustar(nome, spec); // texturas do Drive (25/09/2026)

            var tipo = (string)spec["tipo"];
            var cor = Cor((string)spec["cor"]);
            Material mat;
            if (tipo == "triplanar")
            {
                var shader = Shader.Find("PipaVerse/Triplanar");
                if (shader == null) throw new Exception("Shader PipaVerse/Triplanar não encontrado");
                mat = new Material(shader);
                var set = (string)spec["set"];
                mat.SetColor("_Cor", cor);
                mat.SetTexture("_MapaCor", Tex($"{set}_cor"));
                mat.SetTexture("_MapaNormal", Tex($"{set}_normal"));
                mat.SetTexture("_MapaRugosidade", Tex($"{set}_rugosidade"));
                mat.SetFloat("_Metros", (float)spec["tileMeters"] * (float)spec["scale"]);
                mat.SetFloat("_Rugosidade", (float)spec["roughness"]);
                mat.SetFloat("_EscalaNormal", (float)spec["normalScale"]);
                mat.SetFloat("_TrocaPiso", (bool)spec["floorSwap"] ? 1f : 0f);
                var off = spec["floorOffset"];
                mat.SetVector("_DeslocaPiso", new Vector4((float)off[0], (float)off[1], 0, 0));
            }
            else
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.SetColor("_BaseColor", cor);
                mat.SetFloat("_Cull", 0f); // dois lados, como no jogo original
                mat.doubleSidedGI = true;
                // sem reflexo do céu (só vidro e carros refletem)
                mat.SetFloat("_EnvironmentReflections", 0f);
                mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                mat.SetFloat("_Smoothness", 1f - (float)(spec["roughness"] ?? 0.6f));
                mat.SetFloat("_Metallic", (float)(spec["metalness"] ?? 0f));
                if (tipo == "vidro")
                {
                    // vidro das janelas: escuro, liso, meio transparente
                    mat.SetFloat("_Surface", 1);
                    mat.SetFloat("_Blend", 0);
                    mat.SetOverrideTag("RenderType", "Transparent");
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    mat.SetInt("_ZWrite", 0);
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                    var c = cor; c.a = (float)(spec["opacity"] ?? 0.78f);
                    mat.SetColor("_BaseColor", c);
                    // vidro com manchas: metálico/brilho de uma textura de imperfeições (CC0)
                    mat.SetFloat("_EnvironmentReflections", 1f);
                    mat.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                    var brilho = AssetDatabase.LoadAssetAtPath<Texture2D>(PastaTexturas + "/vidro_brilho.png");
                    if (brilho != null)
                    {
                        mat.SetTexture("_MetallicGlossMap", brilho);
                        mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                        mat.SetFloat("_Smoothness", 1f);
                    }
                }
            }
            mat.name = nome;
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static Texture2D Tex(string nome)
        {
            foreach (var ext in new[] { "jpg", "png" })
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"{PastaTexturas}/{nome}.{ext}");
                if (t != null) return t;
            }
            Debug.LogWarning($"Textura não encontrada: {nome}");
            return null;
        }

        static Color Cor(string hex)
        {
            if (hex.StartsWith("#")) hex = hex.Substring(1);
            return ColorUtility.TryParseHtmlString("#" + hex, out var c) ? c : Color.white;
        }

        // ------------------------------------------------------------ colisores
        static void CriarColisores(JArray lista)
        {
            var raiz = new GameObject("Colisao");
            int n = 0;
            foreach (JObject c in lista)
            {
                var tipo = (string)c["tipo"];
                var go = new GameObject($"{tipo}_{n++}");
                go.transform.SetParent(raiz.transform, false);
                go.transform.position = Pos(c["pos"]);
                go.transform.rotation = Rot(c["rot"]);
                go.isStatic = true;
                if (tipo == "Cuboid")
                {
                    var b = go.AddComponent<BoxCollider>();
                    var h = c["meia"];
                    b.size = new Vector3(2 * (float)h[0], 2 * (float)h[1], 2 * (float)h[2]);
                }
                else if (tipo == "Cylinder" || tipo == "Capsule")
                {
                    // a Unity não tem cilindro: cápsula com a mesma altura total
                    var cap = go.AddComponent<CapsuleCollider>();
                    cap.radius = (float)c["raio"];
                    cap.height = 2 * (float)c["meiaAltura"] + (tipo == "Capsule" ? 2 * cap.radius : 0);
                    cap.direction = 1;
                }
                else if (tipo == "Ball")
                {
                    go.AddComponent<SphereCollider>().radius = (float)c["raio"];
                }
                else
                {
                    Debug.LogWarning($"Colisor não suportado: {tipo}");
                    UnityEngine.Object.DestroyImmediate(go);
                    n--;
                }
            }
            Debug.Log($"Colisores: {n}");
        }

        // ------------------------------------------------------------ pontos
        static void CriarPontos(JObject pontos)
        {
            var raiz = new GameObject("Pontos");
            foreach (var p in pontos.Properties())
            {
                if (p.Name == "pois")
                {
                    var pois = new GameObject("Pois");
                    pois.transform.SetParent(raiz.transform, false);
                    foreach (JObject poi in (JArray)p.Value)
                    {
                        var go = new GameObject($"{poi["id"]} · {poi["name"]}");
                        go.transform.SetParent(pois.transform, false);
                        go.transform.position = Pos(poi["pos"]);
                    }
                    continue;
                }
                var ponto = new GameObject(p.Name);
                ponto.transform.SetParent(raiz.transform, false);
                ponto.transform.position = Pos(p.Value);
            }
        }

        // ------------------------------------------------------------ luz
        static void CriarLuz(JObject ilum)
        {
            var dir = Pos(ilum["sunDir"]); // direção DE ONDE vem o sol
            var sol = new GameObject("Sol").AddComponent<Light>();
            sol.type = LightType.Directional;
            sol.color = Cor((string)ilum["sun"]["cor"]);
            sol.intensity = 2.2f;
            sol.shadows = LightShadows.Soft;
            sol.transform.rotation = Quaternion.LookRotation(-dir.normalized, Vector3.up);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Cor((string)ilum["hemisferio"]["ceu"]) * 0.9f;
            RenderSettings.ambientEquatorColor = Color.Lerp(Cor((string)ilum["hemisferio"]["ceu"]), Cor((string)ilum["hemisferio"]["chao"]), 0.5f) * 0.8f;
            RenderSettings.ambientGroundColor = Cor((string)ilum["hemisferio"]["chao"]) * 0.7f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Cor((string)ilum["fog"]["cor"]);
            RenderSettings.fogStartDistance = (float)ilum["fog"]["perto"];
            RenderSettings.fogEndDistance = (float)ilum["fog"]["longe"];
        }
    }
}
