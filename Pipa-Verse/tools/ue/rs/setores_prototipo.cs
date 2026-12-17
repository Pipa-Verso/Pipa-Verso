// 04/11/2026 (etapa 3, PROTÓTIPO no projeto principal): gera as células e versões distantes do WebSetores SÓ NA MEMÓRIA da cena
// aberta (nada é gravado: nem malhas nem cena). Rodar fora do Play; depois entrar em Play para medir/fotografar e, no fim,
// reabrir a cena SEM salvar (setores_descartar.cs).
using System.Collections.Generic; using System.Linq; using System.Text; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering;
public static class Script {
  const float CELULA = 100f, MIN_PROXY = 3f;
  static readonly string[] Raizes = { "ReeloCityBairros", "ModelosCenario" };
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: fora do Play";
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    if (cena.name != "ReeloCity") return "ERRO: abra a ReeloCity";
    var mat = new Material(Shader.Find("PipaVerse/SetorDistante")) { name = "SetorDistante" };
    int fora = 0, foraScript = 0, foraEstatico = 0;
    var celulas = new Dictionary<Vector2Int, (List<Renderer> detalhe, List<(Mesh m, Matrix4x4 mt, Material[] mats)> proxy, Bounds caixa)>();
    var lodsVistos = new HashSet<LODGroup>();
    foreach (var raiz in cena.GetRootGameObjects().Where(g => Raizes.Contains(g.name)))
    foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>(true)) {
      if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
      if (!Parado(r, out bool porScript)) { fora++; if (porScript) foraScript++; else foraEstatico++; continue; }
      var g = r.GetComponentInParent<LODGroup>(true); var c = r.bounds.center;
      var chave = new Vector2Int(Mathf.FloorToInt(c.x / CELULA), Mathf.FloorToInt(c.z / CELULA));
      if (!celulas.TryGetValue(chave, out var cel)) celulas[chave] = cel = (new List<Renderer>(), new List<(Mesh, Matrix4x4, Material[])>(), r.bounds);
      cel.detalhe.Add(r); cel.caixa.Encapsulate(r.bounds); celulas[chave] = cel;
      if (g != null) { if (!lodsVistos.Add(g)) continue; var lods = g.GetLODs(); if (lods.Length == 0) continue; foreach (var lr in lods[lods.Length - 1].renderers) Adicionar(cel.proxy, lr); }
      else Adicionar(cel.proxy, r);
    }
    var pai = new GameObject("SetoresCidade");
    var corDe = new Dictionary<Material, Color>(); long tris = 0, det = 0;
    foreach (var kv in celulas) {
      var centro = new Vector3((kv.Key.x + 0.5f) * CELULA, 0f, (kv.Key.y + 0.5f) * CELULA);
      var malha = Juntar(kv.Value.proxy, centro, corDe);
      var go = new GameObject($"Setor_{kv.Key.x}_{kv.Key.y}"); go.transform.SetParent(pai.transform, false); go.transform.position = centro;
      if (malha != null) { go.AddComponent<MeshFilter>().sharedMesh = malha; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false; mr.lightProbeUsage = LightProbeUsage.Off; mr.reflectionProbeUsage = ReflectionProbeUsage.Off; tris += malha.GetIndexCount(0) / 3; }
      var s = go.AddComponent<PipaVerse.Mundo.SetorCidade>(); s.detalhe = kv.Value.detalhe.ToArray(); s.caixa = kv.Value.caixa; det += s.detalhe.Length;
    }
    return $"{celulas.Count} células, {det} renderizadores trocados por distância, versão distante {tris / 1000} mil tris; fora {fora} (script {foraScript}, outros {foraEstatico}). NÃO SALVE A CENA.";
  }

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
