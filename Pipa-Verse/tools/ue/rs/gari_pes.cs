using UnityEngine; using System.Linq; using System.Reflection; using UnityEditor; using System.Text;
public static class Script { static PipaVerse.Morador g; static PipaVerse.Avatares.AvatarJogador av; static StringBuilder sb; static int n, ult = -1;
  public static string Run() { g = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).First(m => m.name.Contains("Gari varrendo")); av = g.GetComponent<PipaVerse.Avatares.AvatarJogador>(); sb = new StringBuilder(); n = 0; EditorApplication.update -= T; EditorApplication.update += T; return "ok"; }
  static void T() {
    var vp = g.GetComponent<PipaVerse.VarredorPraca>(); float t = (float)typeof(PipaVerse.VarredorPraca).GetField("tAtual", BindingFlags.Instance|BindingFlags.NonPublic).GetValue(vp); int q = Mathf.RoundToInt(t * 30);
    if (q % 9 != 0 || q == ult) return; ult = q;
    float chao = g.transform.position.y; if (Physics.Raycast(g.transform.position + Vector3.up, Vector3.down, out var h, 3f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) chao = h.point.y;
    sb.Append($"q{q} chao-raiz={(chao - g.transform.position.y)*1000:F0}mm ");
    foreach (var r in av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>()) { var ob = r.bones; var bw = r.sharedMesh.boneWeights; if (bw.Length == 0) continue; var m = new Mesh(); r.BakeMesh(m, true); var vs = m.vertices; var tr = r.transform.localToWorldMatrix; float mn = 9; int c = 0;
      for (int i = 0; i < vs.Length; i++) { var b = ob[bw[i].boneIndex0]; if (b == null || !(b.name.Contains("Foot") || b.name.Contains("Toe"))) continue; c++; mn = Mathf.Min(mn, tr.MultiplyPoint3x4(vs[i]).y - chao); }
      if (c > 0) sb.Append($"[{r.name.Substring(0, System.Math.Min(14, r.name.Length))}..{r.name.Substring(System.Math.Max(0, r.name.Length - 4))} {mn*1000:F0}mm] "); Object.DestroyImmediate(m); }
    sb.Append(" | ");
    if (++n >= 8) { EditorApplication.update -= T; System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/gari/novo_varrer/pes.txt", sb.ToString()); }
  } }
