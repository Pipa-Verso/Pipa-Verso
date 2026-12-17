// Conferência dos NPCs (13/10/2026, pedido do Eduardo: "não podemos alterar as características dos NPCs que existem"):
// para cada ficha de Resources/GeniesNpcs monta o Genies (SDK) e o nosso (MontadorAvatar) e compara parte a parte:
// triângulos que sobram, geometria coincidente e cores. Saída: tools/ue/npcs_conferir.txt (+ lista de diferenças).
using UnityEngine; using System; using System.Linq; using System.Text; using System.Collections.Generic; using Cysharp.Threading.Tasks; using Genies.Sdk; using PipaVerse.AvatarProprio;
public static class Script {
  const string Saida = "D:/Pipa Verse/Pipa-Verse/tools/ue/npcs_conferir.txt";
  static StringBuilder sb; static int ok, ruins;
  public static string Run() { if (!Application.isPlaying) return "fora"; sb = new StringBuilder(); ok = ruins = 0;
    // o índice em memória dos catálogos foi montado antes da extração terminar: refaz
    var fl = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
    foreach (var c in new[] { CatalogoAvatar.Instancia, CatalogoAvatar.Baixo }) if (c != null) { c.GetType().GetField("porId", fl)?.SetValue(c, null); (c.GetType().GetField("carregadas", fl)?.GetValue(c) as System.Collections.IDictionary)?.Clear(); }
    Rodar().Forget(); return "iniciado"; }
  static void L(string s) { sb.Append(s + "\n"); System.IO.File.WriteAllText(Saida, sb.ToString()); }
  static Vector3Int Q(Vector3 v) => new Vector3Int(Mathf.RoundToInt(v.x * 5000), Mathf.RoundToInt(v.y * 5000), Mathf.RoundToInt(v.z * 5000));   // 0,2 mm
  static HashSet<Vector3Int> Pontos(Mesh m, int sub) { var v = m.vertices; var h = new HashSet<Vector3Int>(); foreach (var i in m.GetTriangles(sub)) h.Add(Q(v[i])); return h; }
  // geometria efetiva do nosso renderer: vértices + blendshapes ligados (ex.: cabelo achatado debaixo do boné)
  static HashSet<Vector3Int> PontosEfetivos(SkinnedMeshRenderer r) {
    var m = r.sharedMesh; var v = m.vertices; var dv = new Vector3[v.Length];
    for (int s = 0; s < m.blendShapeCount; s++) {
      float w = r.GetBlendShapeWeight(s); if (w <= 0f) continue;
      int f = m.GetBlendShapeFrameCount(s) - 1; float fw = m.GetBlendShapeFrameWeight(s, f);
      m.GetBlendShapeFrameVertices(s, f, dv, null, null);
      for (int i = 0; i < v.Length; i++) v[i] += dv[i] * (w / fw);
    }
    var h = new HashSet<Vector3Int>(); foreach (var i in m.GetTriangles(0)) h.Add(Q(v[i])); return h;
  }
  static readonly string[] CoresConf = { "_SkinColor", "_ColorBase", "_ColorR", "_ColorG", "_ColorB", "_Color_R", "_Color_G", "_Color_B", "_IrisMainColor", "_ScleraColor", "_PupilColor" };
  static SkinnedMeshRenderer Smr(ManagedAvatar a) => a.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.sharedMesh).OrderByDescending(r => r.sharedMesh.vertexCount).FirstOrDefault();
  static async UniTask<bool> Estavel(ManagedAvatar a, float limite) {
    float t = 0, est = 0; Mesh ult = null;
    while (t < limite) { await UniTask.Yield(); t += Time.unscaledDeltaTime; var r = Smr(a); var m = r ? r.sharedMesh : null;
      if (m == null || m.vertexCount < 50) { est = 0; continue; } if (m != ult) { ult = m; est = 0; continue; } est += Time.unscaledDeltaTime; if (est > 2.5f) return true; }
    return false;
  }
  static async UniTaskVoid Rodar() {
    if (!AvatarSdk.IsLoggedIn) await PipaVerse.Avatares.AvatarJogador.Entrar();   // o jogo não loga mais na Genies; só a ferramenta
    var fichas = Resources.LoadAll<TextAsset>("GeniesNpcs").Where(t => !t.name.EndsWith("_visual")).OrderBy(t => t.name).ToList();
    L($"{DateTime.Now:HH:mm:ss} conferindo {fichas.Count} fichas");
    foreach (var ta in fichas) {
      ManagedAvatar g = null; GameObject n = null; var difs = new List<string>();
      try {
        g = await AvatarSdk.LoadAvatarAsync(new LoadAvatarOptions.ByDefinition { DefinitionToLoad = ta.text, AvatarName = "Conf_G", TargetLods = new[] { AvatarLods.Low } });   // qualidade que os NPCs usam no jogo
        g.Root.transform.position = new Vector3(0, -500, 0);
        if (!await Estavel(g, 40)) difs.Add("Genies não montou");
        var gr = Smr(g); var gm = gr.sharedMesh;
        var faltando = new List<string>();
        n = MontadorAvatar.Montar(ta.text, "Conf_N", faltando, true);
        n.transform.position = new Vector3(0, -600, 0);
        if (faltando.Count > 0) difs.Add("fora do catálogo: " + string.Join(",", faltando));
        var nossas = n.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.sharedMesh).Select(r => (r, pts: PontosEfetivos(r), tri: (int)(r.sharedMesh.GetIndexCount(0) / 3))).ToList();
        var usadas = new HashSet<SkinnedMeshRenderer>();
        for (int i = 0; i < gm.subMeshCount; i++) {
          var gp = Pontos(gm, i); int gtri = (int)(gm.GetIndexCount(i) / 3); var gmat = gr.sharedMaterials[i];
          // a nossa parte com mais vértices em comum
          var melhor = nossas.Where(x => !usadas.Contains(x.r)).Select(x => (x.r, x.tri, comum: x.pts.Count(p => gp.Contains(p)), x.pts.Count)).OrderByDescending(x => x.comum).FirstOrDefault();
          string nome = gmat ? gmat.shader.name.Replace("Shader Graphs/", "") + ":" + gmat.name : "?";
          if (melhor.r == null || melhor.comum == 0) { difs.Add($"parte {i} ({nome}, {gtri} tri) sem par no nosso"); continue; }
          usadas.Add(melhor.r);
          float cob = melhor.comum / (float)Mathf.Max(1, gp.Count);
          if (melhor.tri != gtri) difs.Add($"parte {i} ({nome}): triângulos Genies {gtri} x nosso {melhor.tri}");
          if (cob < 0.995f) difs.Add($"parte {i} ({nome}): geometria em comum {cob * 100:F1}%");
          var nm = melhor.r.sharedMaterial;
          if (gmat && nm) foreach (var p in CoresConf)
            if (gmat.HasProperty(p) && nm.HasProperty(p)) { var a = gmat.GetColor(p); var b = nm.GetColor(p); if (Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) > 0.01f) difs.Add($"parte {i} ({nome}): cor {p} Genies {a} x nosso {b}"); }
        }
        foreach (var x in nossas) if (!usadas.Contains(x.r)) difs.Add($"parte nossa a mais: {x.r.name} ({x.tri} tri)");
      } catch (Exception e) { difs.Add("ERRO " + e.Message); }
      finally { try { g?.Dispose(); } catch { } if (n) UnityEngine.Object.Destroy(n); }
      if (difs.Count == 0) { ok++; L($"OK   {ta.name}"); } else { ruins++; L($"DIF  {ta.name}: " + string.Join(" | ", difs)); }
    }
    L($"{DateTime.Now:HH:mm:ss} FIM: {ok} iguais, {ruins} com diferença");
  }
}
