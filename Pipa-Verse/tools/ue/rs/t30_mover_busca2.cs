using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Text; using System.Text.RegularExpressions;
// 29/10 T30: SÓ LEITURA (modo de edição) — para cada prédio novo que entra em outro, procura o MENOR deslocamento X/Z (passo 0,5 m, até 14 m)
// em que: (1) nenhuma coluna de 0,5 m da malha visual dele se sobrepõe ao volume (colisores reais) de qualquer outro prédio/casa/torre,
// (2) nada do térreo dele fica sobre asfalto/rua. Malha visual em colisor oculto (camada 31, HideAndDontSave), apagada no fim. @ARG@ = nome1|nome2...
public static class Script {
  static int MASK = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12)|(1<<31)|(1<<30));
  static readonly Regex RUA = new Regex(@"^(Asfalto|Rua|R2_)"); static readonly Regex CHAO = new Regex(@"^(Chao|inst24|Quadras_novas_lotes|Asfalto|Calcada|Piso|Patamar|Alameda|Pracas|Praca_piso|Praca_Piso|Rua|R2_|LN_R1|Trilha|Canteiros)");
  static bool EhLod(Renderer r) { var t = r.transform; for (int k = 0; k < 3 && t; k++, t = t.parent) if (t.name.Contains("LOD1") || t.name.Contains("LOD2") || t.name.Contains("_LOD") || t.name == "Longe") return true; return false; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO play";
    var outros = new HashSet<Collider>();
    foreach (var g in new[] { "ReeloCityBairros/CasasNovas", "ReeloCityBairros/Bairro_Centro/PrediosNovos", "ReeloCityBairros/Bairro_Centro/PrediosReais", "ReeloCityBairros/Bairro_Centro/Elevadores_Torres", "Lojas_Rodas" }) { var go = GameObject.Find(g); if (go) foreach (var c in go.GetComponentsInChildren<Collider>(false)) if (c.enabled && !c.isTrigger) outros.Add(c); }
    foreach (Transform t in GameObject.Find("ReeloCityBairros/Bairro_Centro").transform) if (t.name.StartsWith("Predio_") || t.name.StartsWith("Torre_") || t.name.StartsWith("Terraco_")) foreach (var c in t.GetComponentsInChildren<Collider>(false)) if (c.enabled && !c.isTrigger) outros.Add(c);
    var sb = new StringBuilder(); var pn = GameObject.Find("ReeloCityBairros/Bairro_Centro/PrediosNovos").transform;
    foreach (var nome in "@ARG@".Split('|')) { var u = pn.Find(nome); if (!u) { sb.AppendLine("NAO " + nome); continue; }
      var proprios = new HashSet<Collider>(u.GetComponentsInChildren<Collider>(true));
      var rends = u.GetComponentsInChildren<MeshRenderer>(false).Where(r => r.enabled && !EhLod(r)).ToArray(); var b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds);
      var raiz = new GameObject("t30_vis_raiz"); raiz.hideFlags = HideFlags.HideAndDontSave;
      foreach (var r in rends) { var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var g = new GameObject("v"); g.hideFlags = HideFlags.HideAndDontSave; g.layer = 31; g.transform.SetParent(raiz.transform, false);
        g.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation); g.transform.localScale = r.transform.lossyScale; g.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh; }
      Physics.SyncTransforms();
      // colunas ocupadas pelo prédio (no lugar atual), relativas ao centro
      var colsA = new List<(Vector3 off, float lo, float hi)>(); bool hb = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
      for (float x = b.min.x + 0.25f; x < b.max.x; x += 0.5f) for (float z = b.min.z + 0.25f; z < b.max.z; z += 0.5f) {
        var hs = Physics.RaycastAll(new Vector3(x, b.max.y + 1, z), Vector3.down, b.size.y + 2, 1 << 31, QueryTriggerInteraction.Collide); if (hs.Length == 0) continue;
        colsA.Add((new Vector3(x - b.center.x, 0, z - b.center.z), hs.Min(h => h.point.y), hs.Max(h => h.point.y))); }
      Object.DestroyImmediate(raiz);
      var bx = b; bx.Expand(new Vector3(32, 0, 32)); bx.Expand(new Vector3(0, 200, 0)); var viz = new GameObject("t30_viz"); viz.hideFlags = HideFlags.HideAndDontSave; int nviz = 0;
      foreach (var gpn in new[] { "ReeloCityBairros/Bairro_Centro", "ReeloCityBairros/CasasNovas", "Lojas_Rodas" }) { var gg = GameObject.Find(gpn); if (!gg) continue;
        foreach (var r in gg.GetComponentsInChildren<MeshRenderer>(false)) { if (!r.enabled || EhLod(r) || r.transform.IsChildOf(u) || !bx.Intersects(r.bounds)) continue; if (r.bounds.size.y < 1.2f) continue;
          var nm = r.name; if (nm.StartsWith("Palmeira") || nm.StartsWith("Arvore") || nm.StartsWith("Poste") || nm.Contains("Calcada") || nm.Contains("Rua_") || nm.Contains("Canteiro")) continue;
          var tp = r.transform; bool arv = false; while (tp) { if (tp.name.StartsWith("Palmeira") || tp.name.StartsWith("Arvore") || tp.name.StartsWith("Poste") || tp.name.StartsWith("Calcada") || tp.name.StartsWith("Rua")) { arv = true; break; } tp = tp.parent; } if (arv) continue;
          var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var g2 = new GameObject("w"); g2.hideFlags = HideFlags.HideAndDontSave; g2.layer = 30; g2.transform.SetParent(viz.transform, false);
          g2.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation); g2.transform.localScale = r.transform.lossyScale; g2.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh; nviz++; } }
      Physics.SyncTransforms(); Physics.queriesHitBackfaces = true;
      string melhor = null; float melhorD = 1e9f; int testados = 0;
      var dirs = new List<Vector3>(); for (int k = 0; k < 16; k++) { float a = k * 22.5f * Mathf.Deg2Rad; dirs.Add(new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a))); }
      for (float dist = 0f; dist <= 14f && melhor == null; dist += 0.5f) foreach (var d in (dist == 0 ? new List<Vector3> { Vector3.zero } : dirs)) {
        var off = d * dist; testados++; int sobre = 0, rua = 0;
        foreach (var c in colsA) { var p = new Vector3(b.center.x, 0, b.center.z) + c.off + off;
          foreach (var h in Physics.RaycastAll(new Vector3(p.x, c.hi + 0.5f, p.z), Vector3.down, c.hi - c.lo + 0.4f, 1 << 30, QueryTriggerInteraction.Collide)) { if (h.point.y > c.lo + 0.10f) { sobre++; break; } }
          if (sobre > 0) break;
          if (c.lo < b.min.y + 1.0f && Physics.Raycast(new Vector3(p.x, b.min.y + 0.8f, p.z), Vector3.down, out var hg, 3f, MASK, QueryTriggerInteraction.Ignore) && !outros.Contains(hg.collider) && RUA.IsMatch(hg.collider.name)) { rua++; if (rua > 2) break; } }
        if (sobre == 0 && rua <= 2) { melhor = $"dx={off.x:F2} dz={off.z:F2} dist={dist:F1} rua_cols={rua}"; melhorD = dist; break; } }
      Physics.queriesHitBackfaces = hb; Object.DestroyImmediate(viz);
      sb.AppendLine($"{nome}\tcolunas={colsA.Count}\ttestados={testados}\t{(melhor ?? "SEM SOLUCAO ate 14 m")}");
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/predios/mover_busca2.txt", sb.ToString());
    return sb.ToString().Replace("\n", " | ").Replace("\t", " ");
  }
}
