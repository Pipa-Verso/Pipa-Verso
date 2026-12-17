using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Text; using System.Text.RegularExpressions;
// 29/10 T30: SÓ LEITURA (modo de edição) — para cada prédio novo que entra em outro, procura o MENOR deslocamento X/Z (passo 0,5 m, até 14 m)
// em que: (1) nenhuma coluna de 0,5 m da malha visual dele se sobrepõe ao volume (colisores reais) de qualquer outro prédio/casa/torre,
// (2) nada do térreo dele fica sobre asfalto/rua. Malha visual em colisor oculto (camada 31, HideAndDontSave), apagada no fim. @ARG@ = nome1|nome2...
public static class Script {
  static int MASK = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12)|(1<<31));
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
      string melhor = null; float melhorD = 1e9f; int testados = 0;
      var dirs = new List<Vector3>(); for (int k = 0; k < 16; k++) { float a = k * 22.5f * Mathf.Deg2Rad; dirs.Add(new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a))); }
      for (float dist = 0f; dist <= 14f && melhor == null; dist += 0.5f) foreach (var d in (dist == 0 ? new List<Vector3> { Vector3.zero } : dirs)) {
        var off = d * dist; testados++; int sobre = 0, rua = 0;
        foreach (var c in colsA) { var p = new Vector3(b.center.x, 0, b.center.z) + c.off + off;
          foreach (var h in Physics.RaycastAll(new Vector3(p.x, c.hi + 0.5f, p.z), Vector3.down, c.hi - c.lo + 0.4f, MASK, QueryTriggerInteraction.Ignore)) {
            if (proprios.Contains(h.collider)) continue; if (outros.Contains(h.collider) && h.point.y > c.lo + 0.10f) { sobre++; break; } }
          if (sobre > 0) break;
          if (c.lo < b.min.y + 1.0f && Physics.Raycast(new Vector3(p.x, b.min.y + 0.8f, p.z), Vector3.down, out var hg, 3f, MASK, QueryTriggerInteraction.Ignore) && !outros.Contains(hg.collider) && RUA.IsMatch(hg.collider.name)) { rua++; if (rua > 2) break; } }
        if (sobre == 0 && rua <= 2) { melhor = $"dx={off.x:F2} dz={off.z:F2} dist={dist:F1} rua_cols={rua}"; melhorD = dist; break; } }
      Physics.queriesHitBackfaces = hb;
      sb.AppendLine($"{nome}\tcolunas={colsA.Count}\ttestados={testados}\t{(melhor ?? "SEM SOLUCAO ate 14 m")}");
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/predios/mover_busca.txt", sb.ToString());
    return sb.ToString().Replace("\n", " | ").Replace("\t", " ");
  }
}
