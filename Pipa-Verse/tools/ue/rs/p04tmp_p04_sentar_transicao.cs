// 25/11/2026 (P04 SENTAR): amostra a MALHA do corpo a cada 0,1 s contra o TAMPO da cadeira, em TODAS as fases (sentar, sentado, levantar, de_pe).
// sentarh9_cad 75 Pai no piquenique|e no piquenique = "<tag> <seg> <nome1|nome2>". Vértice dentro = até 30 mm ABAIXO de uma face horizontal do tampo (faixa de ±4 cm da altura do assento), na
// mesma vertical — vale para a casca aberta da cadeira de plástico (o mesmo critério (b) do juiz.py). Grava medidas/trans_<tag>.csv (uma linha por
// amostra: t; nome; fase; clipe; coxa°; dentro; por região) e devolve nada além do aviso. Não muda nada no jogo.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Globalization; using System.Reflection;
public static class Script { const string ARG = "sentarh9_cad 75 Pai no piquenique|e no piquenique";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/";
  static readonly CultureInfo CI = CultureInfo.InvariantCulture; const BindingFlags B = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
  class Alvo { public PipaVerse.Morador m; public Transform pivot; public List<Vector3> a = new List<Vector3>(), b = new List<Vector3>(), c = new List<Vector3>(); public Bounds lim; }
  static List<Alvo> alvos; static System.Text.StringBuilder sb; static double t0, dur, prox; static string tag, id; static Mesh bake;
  static string Reg(string n) { if (n.EndsWith("Bind")) n = n.Substring(0, n.Length - 4);
    if (n.Contains("Hand") || n.Contains("ForeArm")) return "mao"; if (n.Contains("Arm") || n.Contains("Shoulder")) return "braco"; if (n.Contains("UpLeg")) return "coxa"; if (n.Contains("Foot") || n.Contains("Toe")) return "pe";
    if (n.Contains("Leg")) return "canela"; if (n.StartsWith("Hips")) return "quadril"; return "tronco"; }
  static void Tampo(Alvo x) {   // faces horizontais na faixa do assento, no espaço do pivô (lidas de novo se a cadeira mudar de lugar não importa: é local)
    x.a.Clear(); x.b.Clear(); x.c.Clear(); var tris = new List<Vector3[]>(); var area = new List<float>(); bool prim = true; var inv = x.pivot.worldToLocalMatrix;
    foreach (var mf in x.pivot.GetComponentsInChildren<MeshFilter>()) { var me = mf.sharedMesh; if (me == null || !me.isReadable) continue; var M = inv * mf.transform.localToWorldMatrix; var vs = me.vertices;
      for (int sm = 0; sm < me.subMeshCount; sm++) { if (me.GetTopology(sm) != MeshTopology.Triangles) continue; var tr = me.GetTriangles(sm);
        for (int i = 0; i + 2 < tr.Length; i += 3) { Vector3 p = M.MultiplyPoint3x4(vs[tr[i]]), q = M.MultiplyPoint3x4(vs[tr[i + 1]]), r = M.MultiplyPoint3x4(vs[tr[i + 2]]);
          if (prim) { x.lim = new Bounds(p, Vector3.zero); prim = false; } x.lim.Encapsulate(p); x.lim.Encapsulate(q); x.lim.Encapsulate(r);
          var n = Vector3.Cross(q - p, r - p); if (n.magnitude < 1e-10f || Mathf.Abs(n.y) < 0.7f * n.magnitude) continue; tris.Add(new[] { p, q, r }); area.Add(0.5f * n.magnitude); } } }
    var hist = new Dictionary<int, float>(); float h = x.lim.size.y;
    for (int t = 0; t < tris.Count; t++) { float cy = (tris[t][0].y + tris[t][1].y + tris[t][2].y) / 3f - x.lim.min.y; if (cy < 0.35f * h || cy > 0.55f * h) continue; int f = Mathf.RoundToInt(cy / 0.01f); hist.TryGetValue(f, out float ar); hist[f] = ar + area[t]; }
    if (hist.Count == 0) return; float ass = x.lim.min.y + hist.OrderByDescending(k => k.Value).First().Key * 0.01f;
    for (int t = 0; t < tris.Count; t++) { float cy = (tris[t][0].y + tris[t][1].y + tris[t][2].y) / 3f; if (Mathf.Abs(cy - ass) > 0.04f) continue; x.a.Add(tris[t][0]); x.b.Add(tris[t][1]); x.c.Add(tris[t][2]); }
  }
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var a = ARG.Split(new[] { ' ' }, 3); tag = a[0]; dur = double.Parse(a[1], CI); var nomes = a[2].Split('|'); alvos = new List<Alvo>();
    foreach (var m in Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).Where(m => m != null && nomes.Any(n => n.Length > 0 && m.name.Contains(n)))) {
      var cad = m.props.FirstOrDefault(o => o != null && o.prop == "banquinho" && o.pivot != null); if (cad == null) continue; var x = new Alvo { m = m, pivot = cad.pivot }; Tampo(x); if (x.a.Count > 0) alvos.Add(x); }
    sb = new System.Text.StringBuilder("t;nome;fase;clipe;coxa_graus;dentro;regioes\n"); t0 = EditorApplication.timeSinceStartup; prox = 0; id = System.Guid.NewGuid().ToString(); SessionState.SetString("p04_st", id);
    EditorApplication.update -= Tick; EditorApplication.update += Tick; return $"transição {tag}: {string.Join(", ", alvos.Select(x => x.m.name))} por {dur:F0} s";
  }
  static void Tick() {
    if (SessionState.GetString("p04_st", "") != id || !EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
    double t = EditorApplication.timeSinceStartup - t0; if (t < prox) return; prox = t + 0.1; if (bake == null) bake = new Mesh();
    foreach (var x in alvos) { if (x.m == null || x.m.model == null || x.pivot == null) continue; var an = x.m.model.Animator; if (an == null || !an.isHuman) continue;
      var cnt = new Dictionary<string, int>(); int dentro = 0; float sy = Mathf.Abs(x.pivot.lossyScale.y); if (sy < 1e-4f) sy = 1f;
      foreach (var smr in an.GetComponentsInChildren<SkinnedMeshRenderer>(false)) { if (!smr.enabled || smr.sharedMesh == null) continue; BoneWeight[] bw = null; try { bw = smr.sharedMesh.boneWeights; } catch { } var bs = smr.bones; if (bw == null || bs == null) continue;
        smr.BakeMesh(bake, true); var M = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one); var vs = bake.vertices;
        for (int i = 0; i < vs.Length && i < bw.Length; i++) { var l = x.pivot.InverseTransformPoint(M.MultiplyPoint3x4(vs[i]));
          if (l.x < x.lim.min.x || l.x > x.lim.max.x || l.z < x.lim.min.z || l.z > x.lim.max.z) continue; bool ach = false;
          for (int k = 0; k < x.a.Count && !ach; k++) { Vector3 p = x.a[k], q = x.b[k], r = x.c[k]; float d = (q.z - r.z) * (p.x - r.x) + (r.x - q.x) * (p.z - r.z); if (Mathf.Abs(d) < 1e-12f) continue;
            float l1 = ((q.z - r.z) * (l.x - r.x) + (r.x - q.x) * (l.z - r.z)) / d, l2 = ((r.z - p.z) * (l.x - r.x) + (p.x - r.x) * (l.z - r.z)) / d, l3 = 1f - l1 - l2; if (l1 < 0f || l2 < 0f || l3 < 0f) continue;
            float fundo = (l1 * p.y + l2 * q.y + l3 * r.y - l.y) * sy; if (fundo > 0f && fundo <= 0.03f) ach = true; }
          if (!ach) continue; dentro++; int b0 = bw[i].boneIndex0; string rg = b0 < bs.Length && bs[b0] != null ? Reg(bs[b0].name) : "?"; cnt.TryGetValue(rg, out int c0); cnt[rg] = c0 + 1; } }
      Transform cx = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg), jx = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
      var fase = typeof(PipaVerse.Morador).GetField("seatPhase", B).GetValue(x.m) as string ?? "-";
      sb.Append(((float)t).ToString("0.00", CI)).Append(';').Append(x.m.name).Append(';').Append(fase).Append(';').Append(x.m.model.Animacao ?? "-").Append(';')
        .Append(cx != null && jx != null ? Vector3.Angle(jx.position - cx.position, Vector3.down).ToString("0", CI) : "-").Append(';').Append(dentro).Append(';').Append(string.Join(" ", cnt.Select(k => k.Key + ":" + k.Value))).Append('\n'); }
    if (t < dur) return; EditorApplication.update -= Tick; System.IO.File.WriteAllText(PASTA + "trans_" + tag + ".csv", sb.ToString());
  }
}
