using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Linq; using System.IO;
// T23 (21/10/2026, Eduardo: "Não consigo chegar perto da porta da loja de bike e nem entrar nela"): nas 3 Reelo Bikes o colisor
// Colisores/Collider_Calcada_Bikes era UMA caixa só (x −4,55..5,04, z 0,75..2,39, 1,15 m de altura) — o exportar_rodas_unity.py
// juntou num retângulo o paraciclo (lado +x) e o calibrador (lado −x), fechando a frente inteira da loja, porta inclusive, com
// uma parede invisível a 0,75 m do vidro. O jogador parava a ~2,7 m da porta (fora do alcance 2,6 m da PortaAutomatica: a porta
// nem abria). Aqui a caixa única sai e entram duas caixas do tamanho real das peças, medidas nos vértices da SM_Calcada.
// Grava o estado anterior em tools/agentes_21-10/T23_loja_bike/antes/colisores_antes.txt. Idempotente. Salva a cena.
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ABORTADO: Play";
    var sb = new StringBuilder(); var antes = new StringBuilder();
    var cena = EditorSceneManager.GetActiveScene();
    var raiz = GameObject.Find("Lojas_Rodas"); if (!raiz) return "sem Lojas_Rodas";
    foreach (Transform pf in raiz.transform) {
      if (!pf.name.StartsWith("PF_loja_bikes_")) continue;
      var col = pf.Find("Colisores"); if (!col) { sb.AppendLine(pf.name + ": sem Colisores"); continue; }
      var velho = col.Find("Collider_Calcada_Bikes");
      if (velho) { var bc = velho.GetComponent<BoxCollider>(); antes.AppendLine($"{pf.name}/Colisores/Collider_Calcada_Bikes BoxCollider center={bc.center:F3} size={bc.size:F3} localPos={velho.localPosition:F3}"); }
      // grupos de vértices da calçada da loja (acima do piso e na frente do vidro): x<0 calibrador, x>0 paraciclo com as 2 BMX
      var calc = pf.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(m => m.name.StartsWith("SM_Calcada"));
      if (!calc || !calc.sharedMesh) { sb.AppendLine(pf.name + ": sem SM_Calcada — nada feito"); continue; }
      var M = pf.worldToLocalMatrix * calc.transform.localToWorldMatrix; Bounds? e = null, d = null;
      foreach (var p0 in calc.sharedMesh.vertices) {
        var p = M.MultiplyPoint3x4(p0); if (p.y < 0.03f || p.z < 0.3f) continue;
        if (p.x < 0) { if (e == null) e = new Bounds(p, Vector3.zero); else { var q = e.Value; q.Encapsulate(p); e = q; } }
        else { if (d == null) d = new Bounds(p, Vector3.zero); else { var q = d.Value; q.Encapsulate(p); d = q; } }
      }
      if (e == null || d == null || e.Value.max.x > -3.5f || d.Value.min.x < 1.5f) { sb.AppendLine($"{pf.name}: grupos inesperados e={e} d={d} — nada feito"); continue; }
      if (velho) Object.DestroyImmediate(velho.gameObject);
      foreach (var n in new[] { "Collider_Calibrador_Bikes", "Collider_Paraciclo_Bikes" }) { var t = col.Find(n); if (t) Object.DestroyImmediate(t.gameObject); }
      foreach (var (n, bb) in new[] { ("Collider_Calibrador_Bikes", e.Value), ("Collider_Paraciclo_Bikes", d.Value) }) {
        var g = new GameObject(n); g.transform.SetParent(col, false);
        var mn = bb.min; mn.y = 0f; var mx = bb.max;              // do chão até o topo da peça
        var c = g.AddComponent<BoxCollider>(); c.center = (mn + mx) / 2f; c.size = mx - mn;
        GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
        sb.AppendLine($"{pf.name}: {n} x {mn.x:F2}..{mx.x:F2} y {mn.y:F2}..{mx.y:F2} z {mn.z:F2}..{mx.z:F2}");
      }
    }
    var dir = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T23_loja_bike/antes/";
    Directory.CreateDirectory(dir); if (antes.Length > 0 && !File.Exists(dir + "colisores_antes.txt")) File.WriteAllText(dir + "colisores_antes.txt", antes.ToString());
    EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
    sb.AppendLine("cena salva");
    return sb.ToString();
  }
}
