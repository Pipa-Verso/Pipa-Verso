#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace PipaVerse.Web
{
    /// <summary>
    /// Cidade por setores (04/11/2026, plano de otimização, etapa 3). Na cena da cópia, depois do WebLod: o cenário parado de
    /// ReeloCityBairros/ModelosCenario é dividido em células de <see cref="CELULA"/> m. Cada célula ganha uma versão distante —
    /// uma malha só, feita do LOD mais simples de cada objeto (objetos menores que <see cref="MIN_PROXY"/> m ficam fora), com a cor
    /// média de cada material nos vértices e o shader PipaVerse/SetorDistante: 1 desenho por célula em vez de centenas. Em jogo
    /// (Mundo.StreamingSetores) longe aparece só ela; perto, o detalhe. Fica de fora (sempre com detalhe): objeto com script
    /// (portas, lojas, objetos de rua…), que não é estático, animado (Skinned), água e panorama. Colisores não mudam.
    /// Relatório: tools/web/relatorio_setores.txt.
    /// </summary>
    public static class WebSetores
    {
        const string Rel = "D:/Pipa Verse/Pipa-Verse/tools/web/";
        const string Pasta = "Assets/WebGerado/Setores";
        const string Cena = "Assets/PipaVerse/Cenas/ReeloCity.unity";
        const float CELULA = 100f, MIN_PROXY = 3f;
        static readonly string[] Raizes = { "ReeloCityBairros", "ModelosCenario" };

        public static void Aplicar()
        {
            var sb = new StringBuilder();
            var cena = EditorSceneManager.OpenScene(Cena, OpenSceneMode.Single);
            foreach (var velho in cena.GetRootGameObjects().Where(g => g.name == "SetoresCidade").ToList()) Object.DestroyImmediate(velho);
            if (AssetDatabase.IsValidFolder(Pasta)) AssetDatabase.DeleteAsset(Pasta);
            Directory.CreateDirectory(Pasta); AssetDatabase.Refresh();
            var mat = new Material(Shader.Find("PipaVerse/SetorDistante")) { name = "SetorDistante", enableInstancing = false };
            AssetDatabase.CreateAsset(mat, Pasta + "/SetorDistante.mat");

            int fora = 0, foraScript = 0, foraEstatico = 0;
            var celulas = new Dictionary<Vector2Int, (List<Renderer> detalhe, List<(Mesh m, Matrix4x4 mt, Material[] mats)> proxy, Bounds caixa)>();
            var lodsVistos = new HashSet<LODGroup>();
            foreach (var raiz in cena.GetRootGameObjects().Where(g => Raizes.Contains(g.name)))
            foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (!Parado(r, out bool porScript)) { fora++; if (porScript) foraScript++; else foraEstatico++; continue; }
                var g = r.GetComponentInParent<LODGroup>(true);
                var c = r.bounds.center;
                var chave = new Vector2Int(Mathf.FloorToInt(c.x / CELULA), Mathf.FloorToInt(c.z / CELULA));
                if (!celulas.TryGetValue(chave, out var cel)) celulas[chave] = cel = (new List<Renderer>(), new List<(Mesh, Matrix4x4, Material[])>(), r.bounds);
                cel.detalhe.Add(r); cel.caixa.Encapsulate(r.bounds); celulas[chave] = cel;
                // versão distante: o LOD mais simples do grupo (uma vez por grupo) ou o próprio objeto sem LOD
                if (g != null)
                {
                    if (!lodsVistos.Add(g)) continue;
                    var lods = g.GetLODs(); if (lods.Length == 0) continue;
                    foreach (var lr in lods[lods.Length - 1].renderers) Adicionar(cel.proxy, lr);
                }
                else Adicionar(cel.proxy, r);
            }

            var pai = new GameObject("SetoresCidade");
            SceneManager_Mover(pai, cena);
            var corDe = new Dictionary<Material, Color>();
            long trisProxy = 0, detalhes = 0;
            foreach (var kv in celulas.OrderBy(k => k.Key.x).ThenBy(k => k.Key.y))
            {
                var (det, prox, caixa) = kv.Value;
                var centro = new Vector3((kv.Key.x + 0.5f) * CELULA, 0f, (kv.Key.y + 0.5f) * CELULA);
                var malha = Juntar(prox, centro, corDe);
                var go = new GameObject($"Setor_{kv.Key.x}_{kv.Key.y}");
                go.transform.SetParent(pai.transform, false);
                go.transform.position = centro;
                go.isStatic = true;
                if (malha != null)
                {
                    AssetDatabase.CreateAsset(malha, $"{Pasta}/setor_{kv.Key.x}_{kv.Key.y}.asset");
                    go.AddComponent<MeshFilter>().sharedMesh = malha;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
                    mr.lightProbeUsage = LightProbeUsage.Off; mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    mr.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                    trisProxy += malha.GetIndexCount(0) / 3;
                }
                var s = go.AddComponent<PipaVerse.Mundo.SetorCidade>();
                s.detalhe = det.ToArray(); s.caixa = caixa; s.bairro = Bairro(caixa.center);
                detalhes += det.Count;
            }
            EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
            AssetDatabase.SaveAssets();
            sb.AppendLine($"Setores: {celulas.Count} células de {CELULA} m; {detalhes} renderizadores de cenário trocados por distância; versão distante {trisProxy / 1000} mil triângulos no total");
            sb.AppendLine($"fora (sempre com detalhe): {fora} — com script {foraScript}, não estático/água/panorama {foraEstatico}");
            foreach (var kv in celulas.OrderByDescending(k => k.Value.detalhe.Count).Take(12)) sb.AppendLine($"  célula {kv.Key}: {kv.Value.detalhe.Count} renderizadores, {Bairro(kv.Value.caixa.center)}");
            File.WriteAllText(Rel + "relatorio_setores.txt", sb.ToString());
            Debug.Log("[Web] " + sb.ToString().Split('\n')[0]);
        }

        static void SceneManager_Mover(GameObject g, UnityEngine.SceneManagement.Scene cena) => UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(g, cena);

        /// <summary>Cenário parado: estático, sem script no objeto nem nos 4 pais acima, fora da água e do panorama.</summary>
        static bool Parado(Renderer r, out bool porScript)
        {
            porScript = false;
            if (!r.gameObject.isStatic) return false;
            if (r.gameObject.layer == PipaVerse.Tri.CamadaPanorama) return false;
            foreach (var m in r.sharedMaterials) if (m != null && m.shader != null && m.shader.name.Contains("Agua")) return false;
            var t = r.transform;
            for (int i = 0; i < 5 && t != null; i++, t = t.parent)
                if (t.GetComponents<MonoBehaviour>().Any(b => b != null)) { porScript = true; return false; }
            return true;
        }

        static void Adicionar(List<(Mesh, Matrix4x4, Material[])> lista, Renderer r)
        {
            if (r == null || r.bounds.size.magnitude < MIN_PROXY) return;
            var f = r.GetComponent<MeshFilter>(); if (f == null || f.sharedMesh == null) return;
            lista.Add((f.sharedMesh, r.transform.localToWorldMatrix, r.sharedMaterials));
        }

        /// <summary>Uma malha (posições relativas a <paramref name="centro"/>, normais, cor média do material por vértice).</summary>
        static Mesh Juntar(List<(Mesh m, Matrix4x4 mt, Material[] mats)> itens, Vector3 centro, Dictionary<Material, Color> corDe)
        {
            var pos = new List<Vector3>(); var nor = new List<Vector3>(); var cor = new List<Color32>(); var idx = new List<int>();
            var vb = new List<Vector3>(); var nb = new List<Vector3>(); var ib = new List<int>();
            foreach (var (m, mt, mats) in itens)
            {
                vb.Clear(); nb.Clear(); m.GetVertices(vb); m.GetNormals(nb);
                var nm = mt.inverse.transpose;
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    var mat = s < mats.Length ? mats[s] : mats.LastOrDefault();
                    Color32 c = CorMedia(mat, corDe);
                    ib.Clear(); m.GetTriangles(ib, s);
                    int b0 = pos.Count;
                    var mapa = new Dictionary<int, int>();
                    foreach (int i in ib)
                    {
                        if (!mapa.TryGetValue(i, out int ni))
                        {
                            ni = pos.Count; mapa[i] = ni;
                            pos.Add(mt.MultiplyPoint3x4(vb[i]) - centro);
                            nor.Add(i < nb.Count ? nm.MultiplyVector(nb[i]).normalized : Vector3.up);
                            cor.Add(c);
                        }
                        idx.Add(ni);
                    }
                }
            }
            if (idx.Count == 0) return null;
            var malha = new Mesh { name = "setor", indexFormat = IndexFormat.UInt32 };
            malha.SetVertices(pos); malha.SetNormals(nor); malha.SetColors(cor); malha.SetTriangles(idx, 0);
            malha.RecalculateBounds(); malha.UploadMeshData(true);
            return malha;
        }

        static readonly string[] Texs = { "baseColorTexture", "_BaseMap", "_MainTex", "_BaseColorMap" };
        static readonly string[] Cores = { "baseColorFactor", "_BaseColor", "_Color" };

        /// <summary>Cor média do material: média da textura de cor (reduzida na placa a 16×16) × a cor do material; cacheada.</summary>
        static Color CorMedia(Material m, Dictionary<Material, Color> cache)
        {
            if (m == null) return Color.gray;
            if (cache.TryGetValue(m, out var c)) return c;
            c = Color.white;
            foreach (var n in Cores) if (m.HasProperty(n)) { c = m.GetColor(n); break; }
            foreach (var n in Texs)
            {
                if (!m.HasProperty(n) || !(m.GetTexture(n) is Texture t)) continue;
                var rt = RenderTexture.GetTemporary(16, 16, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(t, rt);
                var ant = RenderTexture.active; RenderTexture.active = rt;
                var px = new Texture2D(16, 16, TextureFormat.RGBA32, false); px.ReadPixels(new Rect(0, 0, 16, 16), 0, 0); px.Apply();
                RenderTexture.active = ant; RenderTexture.ReleaseTemporary(rt);
                Color s = Color.black; foreach (var p in px.GetPixels()) s += p; s /= 256f;
                Object.DestroyImmediate(px);
                c = new Color(c.r * s.r, c.g * s.g, c.b * s.b, 1f);
                break;
            }
            // a cor do vértice entra no shader como está: no espaço linear do projeto ela precisa ir linear
            c.a = 1f; c = c.linear; cache[m] = c;
            return c;
        }

        /// <summary>Bairro (caixas de PovoarCidade) do ponto, para o relatório.</summary>
        static string Bairro(Vector3 p)
        {
            (string n, Vector3 c, Vector2 h)[] b = { ("Vila", new Vector3(0, 0, -50), new Vector2(150, 180)), ("LajeNova", new Vector3(-10, 0, 323), new Vector2(165, 125)),
                ("Arena", new Vector3(371, 0, 49), new Vector2(168, 150)), ("Centro", new Vector3(371, 0, 371.5f), new Vector2(160, 157)),
                ("Parque", new Vector3(778, 0, 354), new Vector2(190, 142)), ("Praca", new Vector3(771, 0, 40), new Vector2(184, 124)) };
            foreach (var x in b) if (Mathf.Abs(p.x - x.c.x) <= x.h.x && Mathf.Abs(p.z - x.c.z) <= x.h.y) return x.n;
            return "entre bairros";
        }
    }
}
#endif
