// O12L (15/11): só lê. Mapa do chão em volta de cada prédio da lista (grade de 0,25 m, prédio + 16 m em volta), para achar para onde
// mover o prédio sem pisar em rua nem calçada. Cada célula: A = asfalto, C = calçada pública (Calcadas*), L = lote/quarteirão/grama,
// X = outra construção (LP_, CasaNova_, Predio_, Torre_, Terraco_, escada, muro...), o = objeto pequeno (árvore, poste, banco...), ? = nada.
// O próprio prédio (e o que é filho dele) é ignorado. Saída: tools/agentes_2026-11-12/o12l/raster_<nome>.json
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic; using System.Globalization;
public static class Script {
  static readonly string[] PEQ = { "poste", "arvore", "palmeira", "semaforo", "placa", "lixeira", "banco", "hidrante", "orelhao", "cone", "lombada", "luminaria", "vaso", "planta", "arbusto", "bueiro", "boca", "tampa", "grelha", "bicicletario", "parada", "ponto_onibus" };
  static string F(float v) => v.ToString("F3", CultureInfo.InvariantCulture);
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    Physics.SyncTransforms();
    var nomes = "@ARG@".Split(',');
    var lgs = Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    var sbr = new StringBuilder(); var buf = new RaycastHit[64];
    foreach (var nome in nomes) {
      var raiz = lgs.FirstOrDefault(l => l.name == nome)?.transform ?? GameObject.Find(nome)?.transform;
      if (raiz == null) { sbr.Append(nome + " NÃO ACHADO\n"); continue; }
      var rs = raiz.GetComponentsInChildren<Renderer>(true); var vb = rs[0].bounds; foreach (var r in rs) vb.Encapsulate(r.bounds);
      // caixas no espaço da raiz: visual (LOD0) e colisor
      var lg = raiz.GetComponent<LODGroup>(); var lod0 = lg != null ? lg.GetLODs()[0].renderers.Where(x => x != null).ToArray() : rs;
      Bounds vis = default; bool tem = false;
      foreach (var x in lod0) { var mf = x.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue; foreach (var v in mf.sharedMesh.vertices) { var p = raiz.InverseTransformPoint(x.transform.TransformPoint(v)); if (!tem) { vis = new Bounds(p, Vector3.zero); tem = true; } else vis.Encapsulate(p); } }
      var bc = raiz.GetComponentInChildren<BoxCollider>(true); Bounds col = vis;
      if (bc != null) { tem = false; for (int i = 0; i < 8; i++) { var c = bc.center + Vector3.Scale(bc.size * 0.5f, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)); var p = raiz.InverseTransformPoint(bc.transform.TransformPoint(c)); if (!tem) { col = new Bounds(p, Vector3.zero); tem = true; } else col.Encapsulate(p); } }
      float M = 16f, R = 0.25f; float x0 = vb.min.x - M, z0 = vb.min.z - M; int nx = Mathf.CeilToInt((vb.size.x + 2 * M) / R), nz = Mathf.CeilToInt((vb.size.z + 2 * M) / R);
      var linhas = new string[nz]; var donos = new Dictionary<char, HashSet<string>> { { 'X', new HashSet<string>() }, { 'o', new HashSet<string>() } };
      for (int j = 0; j < nz; j++) { var sb = new StringBuilder(nx);
        for (int i = 0; i < nx; i++) {
          float x = x0 + (i + 0.5f) * R, z = z0 + (j + 0.5f) * R; char ch = '?'; float chao = float.NegativeInfinity; char chaoT = '?';
          int n = Physics.RaycastNonAlloc(new Vector3(x, 150f, z), Vector3.down, buf, 300f, ~0, QueryTriggerInteraction.Ignore);
          bool X = false, o = false; string dx = null, dob = null;
          for (int k = 0; k < n; k++) { var c = buf[k].collider; if (c.transform.IsChildOf(raiz)) continue; var nm = c.name.ToLowerInvariant(); var cb = c.bounds; float y = buf[k].point.y;
            bool chaoLike = cb.size.y < 1.0f && cb.size.x > 3f && cb.size.z > 3f;
            if (nm.StartsWith("asfalto") && !nm.StartsWith("asfalto_base")) { if (y > chao) { chao = y; chaoT = 'A'; } continue; }
            if (nm.StartsWith("asfalto_base") || nm.StartsWith("chao_grama")) { if (y > chao) { chao = y; chaoT = 'L'; } continue; }
            if (nm.Contains("calcada") || nm.Contains("calçada")) { if (y > chao) { chao = y; chaoT = nm.StartsWith("calcadas") || nm.Contains("calcada_externa") || nm.Contains("calcada_rua") ? 'C' : 'L'; } continue; }
            if (chaoLike && cb.max.y < 1.2f) { if (y > chao) { chao = y; chaoT = 'L'; } continue; }
            if (c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic) continue;
            if (cb.max.y < 0.4f) continue;
            if (PEQ.Any(p => nm.Contains(p) || (c.transform.parent && c.transform.parent.name.ToLowerInvariant().Contains(p)))) { o = true; dob = c.name; }
            else if (cb.min.y < 4f) { X = true; dx = (c.GetComponentInParent<LODGroup>(true)?.name ?? c.name); }
          }
          ch = X ? 'X' : o ? 'o' : chaoT; if (X && donos['X'].Count < 30) donos['X'].Add(dx); if (o && !X && donos['o'].Count < 40) donos['o'].Add(dob);
          sb.Append(ch); }
        linhas[j] = sb.ToString(); }
      var js = new StringBuilder($"{{\"nome\":\"{nome}\",\"x0\":{F(x0)},\"z0\":{F(z0)},\"res\":{F(R)},\"nx\":{nx},\"nz\":{nz},\"p\":[{F(raiz.position.x)},{F(raiz.position.y)},{F(raiz.position.z)}],\"yaw\":{F(raiz.eulerAngles.y)},");
      js.Append($"\"vis_min\":[{F(vis.min.x)},{F(vis.min.y)},{F(vis.min.z)}],\"vis_max\":[{F(vis.max.x)},{F(vis.max.y)},{F(vis.max.z)}],\"col_min\":[{F(col.min.x)},{F(col.min.y)},{F(col.min.z)}],\"col_max\":[{F(col.max.x)},{F(col.max.y)},{F(col.max.z)}],");
      js.Append($"\"donosX\":[{string.Join(",", donos['X'].Select(d => "\"" + d.Replace("\"", "") + "\""))}],\"donosO\":[{string.Join(",", donos['o'].Select(d => "\"" + d.Replace("\"", "") + "\""))}],\"linhas\":[{string.Join(",", linhas.Select(l => "\"" + l.Replace("\"", "'") + "\""))}]}}");
      System.IO.File.WriteAllText($"D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12l/raster_{nome}.json", js.ToString());
      sbr.Append($"{nome}: {nx}x{nz} células; X {string.Join(",", donos['X'].Take(12))}\n");
    }
    return sbr.ToString();
  }
}
