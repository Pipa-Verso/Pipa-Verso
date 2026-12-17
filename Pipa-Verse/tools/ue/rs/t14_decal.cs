using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
// T14: plano decorativo (mural, placa) colado na parede com a face virada PARA a parede: de fora a cápsula atravessa o plano
// e fica presa no vão de poucos cm entre ele e a parede. Só lê; lista em decal_invertido.txt
public static class Script { public static string Run() {
  int mask = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12)); var sb = new StringBuilder(); int n = 0, k = 0;
  bool hb = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
  foreach (var mc in Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
    if (!mc.enabled || mc.convex || !mc.sharedMesh || !mc.sharedMesh.isReadable || mc.gameObject.layer == 12 || mc.sharedMesh.vertexCount > 400) continue;
    var m = mc.sharedMesh; var tr = mc.transform; var v = m.vertices; var t = m.triangles; var mat = tr.localToWorldMatrix;
    Vector3 nsum = Vector3.zero; float area = 0;
    for (int i = 0; i < t.Length; i += 3) { var a = mat.MultiplyPoint3x4(v[t[i]]); var b = mat.MultiplyPoint3x4(v[t[i+1]]); var c = mat.MultiplyPoint3x4(v[t[i+2]]); var cr = Vector3.Cross(b - a, c - a); nsum += cr; area += cr.magnitude * 0.5f; }
    if (area < 0.5f) continue;
    var nn = nsum.normalized; if (nsum.magnitude * 0.5f < 0.95f * area) continue;      // não é plano (normais não concordam)
    if (Mathf.Abs(nn.y) > 0.5f) continue;                                               // só planos em pé
    if (mc.bounds.max.y < 0.3f) continue;
    n++;
    // amostra 9 pontos do plano: atrás da face (no sentido da normal) tem parede a ≤ 0,25 m?
    int colado = 0, tot = 0; var bb = mc.bounds;
    for (int i = 0; i < t.Length && tot < 12; i += 3) { var c = (mat.MultiplyPoint3x4(v[t[i]]) + mat.MultiplyPoint3x4(v[t[i+1]]) + mat.MultiplyPoint3x4(v[t[i+2]])) / 3f; tot++;
      if (Physics.RaycastAll(c - nn * 0.01f, nn, 0.25f, mask, QueryTriggerInteraction.Ignore).Any(h => h.collider != mc)) colado++; }
    if (tot > 0 && colado >= tot * 0.6f) { k++; sb.AppendLine($"{Caminho(tr)}\tv={v.Length}\tn={nn:F2}\tb={bb.center:F1}/{bb.size:F1}"); }
  }
  Physics.queriesHitBackfaces = hb;
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T14_preso_predios/decal_invertido.txt", sb.ToString());
  return $"planos_em_pe={n} virados_para_parede={k}";
}
  static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
}
