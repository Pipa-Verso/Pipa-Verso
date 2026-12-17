// [20/10/2026] T6 — LAJE NOVA: lixo / objetos enterrados. ARG = "listar" (só mede) ou "aplicar" (corrige, salva, conta !u!115).
//  1) 16 casas (+2 apagadas) de CasasNovas/LajeNova com a base em y=0 dentro do Patamar_Medio (6,25 m): só o telhado saía do piso = "placas
//     escuras soltas no chão". Sobem até o chão medido por raio (ignora CasasNovas). Depois confere OverlapBox contra o que não é chão.
//  2) CasaNova_LajeNova_0676/0677 inteiras dentro do Patamar_Alto (base 0, piso 12,25) — invisíveis, e o lugar delas em cima já
//     é das CasaMais_LN_018/019 -> apagadas.
//     0632 (Arvore_37 entraria 34 vértices na casa) e 0640 (Lona_Patio_Vermelha, 55 vértices) não cabem subidas -> apagadas.
//  3) Bairro_LajeNova/Sinalizacao e /Bueiros: malha com 0 triângulos + colisor vazio -> apagados.
//  4) CasaNova_LajeNova_0653/Longe: 3 renderers SEM malha (LOD de longe vazio: a casa sumia de longe) -> recebem a malha de perto.
// Não mexe nas casas do plano do T11 (0631/0633/0634/0637/0686..0690).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script {
  static readonly string[] SUBIR = { "0614","0615","0616","0617","0621","0623","0625","0626","0627","0628","0636","0638","0639","0641","0642","0643" };
  static readonly string[] APAGAR_CASA = { "0676", "0677", "0632", "0640" };
  static bool EhChao(Collider c) { var n = c.name; return n.Contains("Patamar") || n.Contains("Chao") || n.Contains("Calcada") || n.Contains("Asfalto") || n.Contains("Guarda_corpos") || n.Contains("Rampa_Guarda"); }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    bool aplicar = "aplicar" == "aplicar"; var s = new System.Text.StringBuilder(); var I = System.Globalization.CultureInfo.InvariantCulture;
    var raiz = GameObject.Find("ReeloCityBairros").transform; var cn = raiz.Find("CasasNovas"); var ln = cn.Find("LajeNova"); var bl = raiz.Find("Bairro_LajeNova");
    var cena = raiz.gameObject.scene;
    if (aplicar) { /* MUDANÇA 18:35: sem fila; salva na mesma chamada */
      var bk = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T6_laje_lixo/antes/ReeloCity_antes_T6.unity";
      if (!System.IO.File.Exists(bk)) System.IO.File.Copy(System.IO.Path.GetFullPath(cena.path), bk); }
    Physics.SyncTransforms();
    Transform Casa(string id) { foreach (Transform t in ln) if (t.name.StartsWith("CasaNova_LajeNova_" + id + "_")) return t; return null; }
    Bounds Caixa(Transform t) { var rs = t.GetComponentsInChildren<Renderer>().Where(r => r.transform.parent.name != "Longe" && r.bounds.size.sqrMagnitude > 0).ToArray(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }
    // 1) subir
    foreach (var id in SUBIR) { var t = Casa(id); if (!t) { s.Append($"{id}: NAO ACHEI; "); continue; }
      var b = Caixa(t);
      var hits = Physics.RaycastAll(new Vector3(b.center.x, b.max.y + 60, b.center.z), Vector3.down, 200, ~0, QueryTriggerInteraction.Ignore).Where(h => !h.collider.transform.IsChildOf(cn)).OrderBy(h => h.distance).ToList();
      if (hits.Count == 0) { s.Append($"{id}: sem chão; "); continue; }
      var h0 = hits[0]; float dy = h0.point.y - b.min.y;
      if (!h0.collider.name.Contains("Patamar_Medio") || dy < 5f || dy > 7f) { s.Append($"{id}: chão inesperado {h0.collider.name} {h0.point.y:F2} dy={dy:F2} — pulei; "); continue; }
      // OverlapBox na posição nova (caixa recuada 0,3 m, começando 0,3 m acima do chão)
      var nb = new Bounds(b.center + Vector3.up * dy, b.size); var ext = nb.extents - new Vector3(0.3f, 0, 0.3f); var cc = nb.center; cc.y += 0.15f; ext.y -= 0.15f;
      var meus = new HashSet<Collider>(t.GetComponentsInChildren<Collider>(true));
      var bate = Physics.OverlapBox(cc, ext, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore).Where(c => !meus.Contains(c) && !EhChao(c)).Select(c => c.name).Distinct().ToList();
      s.Append($"{id}: base {b.min.y:F2} -> {h0.point.y:F2} (dy {dy:+0.00;-0.00}) xz=({b.center.x:F1},{b.center.z:F1}) bate=[{string.Join(",", bate.Take(5))}]; ");
      if (aplicar) { Undo.RecordObject(t, "T6"); t.position += Vector3.up * dy; }
    }
    // 2) apagar casas enterradas sob o Patamar_Alto
    foreach (var id in APAGAR_CASA) { var t = Casa(id); if (!t) { s.Append($"{id}: NAO ACHEI; "); continue; } var b = Caixa(t);
      s.Append($"APAGAR {t.name} base {b.min.y:F2} topo {b.max.y:F2} xz=({b.center.x:F1},{b.center.z:F1}); "); if (aplicar) Object.DestroyImmediate(t.gameObject); }
    // 3) malhas vazias do bairro
    foreach (var n in new[] { "Sinalizacao", "Bueiros" }) { var t = bl.Find(n); if (!t) { s.Append($"{n}: já não existe; "); continue; }
      var mf = t.GetComponent<MeshFilter>(); int tri = mf && mf.sharedMesh ? mf.sharedMesh.triangles.Length / 3 : -1;
      s.Append($"{n}: tris={tri} filhos={t.childCount}; "); if (aplicar && tri == 0 && t.childCount == 0) Object.DestroyImmediate(t.gameObject); }
    // 4) LOD de longe sem malha
    foreach (Transform casa in ln) { var lo = casa.Find("Longe"); if (!lo) continue;
      foreach (Transform f in lo) { var mf = f.GetComponent<MeshFilter>(); if (!mf || mf.sharedMesh) continue; var perto = casa.Find(f.name); var pm = perto ? perto.GetComponent<MeshFilter>() : null;
        s.Append($"LONGE_VAZIO {casa.name}/{f.name} perto={(pm && pm.sharedMesh ? pm.sharedMesh.name : "nada")}; ");
        if (aplicar && pm && pm.sharedMesh) { mf.sharedMesh = pm.sharedMesh; f.localPosition = perto.localPosition; f.localRotation = perto.localRotation; f.localScale = perto.localScale; } } }
    if (aplicar) { EditorSceneManager.MarkSceneDirty(cena); bool ok = EditorSceneManager.SaveScene(cena);
      int u = System.Text.RegularExpressions.Regex.Matches(System.IO.File.ReadAllText(System.IO.Path.GetFullPath(cena.path)), @"--- !u!115 ").Count; s.Append($" SALVO={ok} !u!115={u}"); }
    var o = s.ToString(); System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T6_laje_lixo/corrigir_" + "aplicar" + ".txt", o.Replace("; ", "\n")); return o.Length > 3000 ? o.Substring(0, 3000) : o;
  }
}
