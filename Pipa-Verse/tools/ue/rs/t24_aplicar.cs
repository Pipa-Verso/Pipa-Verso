using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Linq; using System.IO; using System.Collections.Generic;
// T24 (21/10/2026, Eduardo: "A mesma coisa que acontece na loja de bike acontece na loja de skate"): nas 3 Reelo Skate o colisor
// Colisores/Collider_Calcada_Skate era UMA caixa só (9,2 m de largura, z local 0,70..1,63, ~0,95 m de altura) cobrindo a frente
// inteira da loja — o expositor de shapes (um lado) e o banco (outro lado) viraram um retângulo único, com a porta no meio:
// parede invisível a ~0,63 m do vidro, a cápsula do jogador parava longe da porta. Aqui a caixa única sai e entram duas caixas
// do tamanho real das peças, medidas nos vértices da SM_Calcada (separadas pelo maior vão em x, que tem de conter a porta).
// Grava o estado anterior em tools/agentes_21-10/T24_loja_skate/antes/colisores_antes.txt. Idempotente. Salva a cena.
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ABORTADO: Play";
    var sb = new StringBuilder(); var antes = new StringBuilder();
    var cena = EditorSceneManager.GetActiveScene();
    var raiz = GameObject.Find("Lojas_Rodas"); if (!raiz) return "sem Lojas_Rodas";
    foreach (Transform pf in raiz.transform) {
      if (!pf.name.StartsWith("PF_loja_skate_")) continue;
      var col = pf.Find("Colisores"); if (!col) { sb.AppendLine(pf.name + ": sem Colisores"); continue; }
      var velho = col.Find("Collider_Calcada_Skate");
      if (velho) { var bc = velho.GetComponent<BoxCollider>(); antes.AppendLine($"{pf.name}/Colisores/Collider_Calcada_Skate BoxCollider center={bc.center:F4} size={bc.size:F4} localPos={velho.localPosition:F3} localRot={velho.localEulerAngles:F1}"); }
      var calc = pf.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(m => m.name.StartsWith("SM_Calcada"));
      if (!calc || !calc.sharedMesh) { sb.AppendLine(pf.name + ": sem SM_Calcada — nada feito"); continue; }
      var M = pf.worldToLocalMatrix * calc.transform.localToWorldMatrix;
      var pts = calc.sharedMesh.vertices.Select(p0 => M.MultiplyPoint3x4(p0)).Where(p => p.y >= 0.03f && p.z >= 0.3f).ToList();
      if (pts.Count < 10) { sb.AppendLine(pf.name + ": poucos vértices — nada feito"); continue; }
      var xs = pts.Select(p => p.x).OrderBy(x => x).ToList(); float gap = 0f, corte = 0f;
      for (int i = 1; i < xs.Count; i++) if (xs[i] - xs[i - 1] > gap) { gap = xs[i] - xs[i - 1]; corte = (xs[i] + xs[i - 1]) / 2f; }
      float gEsq = xs.Where(x => x < corte).Max(), gDir = xs.Where(x => x > corte).Min();
      if (gEsq > -0.9f || gDir < 0.9f) { sb.AppendLine($"{pf.name}: vão {gEsq:F2}..{gDir:F2} não contém a porta (−0,9..0,9) — nada feito"); continue; }
      Bounds Caixa(IEnumerable<Vector3> ps) { var l = ps.ToList(); var b = new Bounds(l[0], Vector3.zero); foreach (var p in l) b.Encapsulate(p); return b; }
      var e = Caixa(pts.Where(p => p.x < corte)); var d = Caixa(pts.Where(p => p.x > corte));
      if (velho) Object.DestroyImmediate(velho.gameObject);
      foreach (var n in new[] { "Collider_CalcadaEsq_Skate", "Collider_CalcadaDir_Skate" }) { var t = col.Find(n); if (t) Object.DestroyImmediate(t.gameObject); }
      foreach (var (n, bb) in new[] { ("Collider_CalcadaEsq_Skate", e), ("Collider_CalcadaDir_Skate", d) }) {
        var g = new GameObject(n); g.transform.SetParent(col, false);
        var mn = bb.min; mn.y = 0f; var mx = bb.max;
        var c = g.AddComponent<BoxCollider>(); c.center = (mn + mx) / 2f; c.size = mx - mn;
        GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
        sb.AppendLine($"{pf.name}: {n} x {mn.x:F2}..{mx.x:F2} y {mn.y:F2}..{mx.y:F2} z {mn.z:F2}..{mx.z:F2}");
      }
    }
    var dir = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T24_loja_skate/antes/";
    Directory.CreateDirectory(dir); if (antes.Length > 0 && !File.Exists(dir + "colisores_antes.txt")) File.WriteAllText(dir + "colisores_antes.txt", antes.ToString());
    EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
    sb.AppendLine("cena salva");
    return sb.ToString();
  }
}
