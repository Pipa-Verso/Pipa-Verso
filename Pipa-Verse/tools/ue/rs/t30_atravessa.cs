using UnityEngine; using UnityEditor; using System.Text; using System.Linq; using System.Collections.Generic;
// 29/10 T30: SÓ LEITURA (modo de edição) — o jogador atravessa superfície VISÍVEL? Cópia da malha visual em colisor oculto (camada 31, HideAndDontSave),
// cápsula do jogador (CharacterController) anda de fora para dentro em 16 direções; se o corpo (r 0,20, 0,4–1,6 m) tocar malha visível = ATRAVESSA.
// @ARG@ = grupo|ini|fim
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/predios/";
  const int TL = 31; static int MASK = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12)|(1<<TL));
  static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  static bool EhLod(Renderer r) { var t = r.transform; for (int k = 0; k < 3 && t; k++, t = t.parent) if (t.name.Contains("LOD1") || t.name.Contains("_LOD") || t.name == "Longe") return true; return false; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO play";
    var a = "@ARG@".Split('|'); string grupo = a[0]; int ini = int.Parse(a[1]), fim = int.Parse(a[2]);
    var pai = GameObject.Find(grupo.Substring(0, grupo.LastIndexOf('/'))); string pre = grupo.Substring(grupo.LastIndexOf('/') + 1).TrimEnd('*');
    var unids = new List<Transform>(); foreach (Transform c in pai.transform) if (c.name.StartsWith(pre) && c.gameObject.activeInHierarchy) unids.Add(c);
    var t0 = System.DateTime.Now;
    bool ign = Physics.GetIgnoreLayerCollision(9, TL); Physics.IgnoreLayerCollision(9, TL, true);
    var go = new GameObject("t30_cc_tmp"); go.hideFlags = HideFlags.HideAndDontSave; go.layer = 9;
    var cc = go.AddComponent<CharacterController>(); cc.radius = 0.32f; cc.height = 1.84f; cc.center = new Vector3(0, 0.92f, 0); cc.stepOffset = 0.3f; cc.slopeLimit = 50; cc.skinWidth = 0.02f; cc.minMoveDistance = 0;
    var sb = new StringBuilder(); int nU = 0, nS = 0, nA = 0; var unAtr = new HashSet<string>();
    try {
    for (int ui = ini; ui < Mathf.Min(fim, unids.Count); ui++) {
      var u = unids[ui];
      var rends = u.GetComponentsInChildren<MeshRenderer>(false).Where(r => r.enabled && !EhLod(r)).ToArray(); if (rends.Length == 0) continue;
      var b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds); if (b.size.y < 1.5f) continue; nU++;
      var temps = new List<GameObject>(); var fonte = new Dictionary<Collider, string>();
      foreach (var r in rends) { var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || mf.sharedMesh.vertexCount < 3) continue;
        var tg = new GameObject("t30_vis"); tg.hideFlags = HideFlags.HideAndDontSave; tg.layer = TL;
        tg.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation); tg.transform.localScale = r.transform.lossyScale;
        var mc = tg.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; temps.Add(tg); fonte[mc] = r.name; }
      Physics.SyncTransforms();
      for (int k = 0; k < 16; k++) {
        float an = k * 22.5f * Mathf.Deg2Rad; var d = new Vector3(Mathf.Sin(an), 0, Mathf.Cos(an));
        float ext = Mathf.Abs(d.x) * b.extents.x + Mathf.Abs(d.z) * b.extents.z;
        var lado = Vector3.Cross(Vector3.up, d); float le = Mathf.Abs(lado.x) * b.extents.x + Mathf.Abs(lado.z) * b.extents.z;
        foreach (float off in new[] { 0f, 0.45f, -0.45f }) {
          var alvo = new Vector3(b.center.x, 0, b.center.z) + lado * le * off;
          var p0 = alvo + d * (ext + 1.5f);
          if (!Physics.Raycast(new Vector3(p0.x, b.min.y + 3f, p0.z), Vector3.down, out var hc, 10f, MASK, QueryTriggerInteraction.Ignore)) continue;
          p0.y = hc.point.y + 0.03f;
          if (Physics.CheckCapsule(p0 + Vector3.up * 0.34f, p0 + Vector3.up * 1.5f, 0.3f, MASK, QueryTriggerInteraction.Ignore)) continue;
          if (Physics.CheckCapsule(p0 + Vector3.up * 0.4f, p0 + Vector3.up * 1.6f, 0.2f, 1 << TL, QueryTriggerInteraction.Ignore)) continue;
          nS++; go.transform.position = p0; Physics.SyncTransforms();
          int enc = 0; float maxD = 2 * ext + 3f; string achou = null; Vector3 onde = Vector3.zero;
          for (int s = 0; s < 500; s++) {
            var antes = go.transform.position; cc.Move(-d * 0.12f + Vector3.down * 0.3f);
            var p = go.transform.position; var mv = p - antes; mv.y = 0;
            var hs = Physics.OverlapCapsule(p + Vector3.up * 0.45f, p + Vector3.up * 1.6f, 0.18f, 1 << TL, QueryTriggerInteraction.Ignore);
            if (hs.Length > 0) { achou = fonte.TryGetValue(hs[0], out var fn) ? fn : hs[0].name; onde = p; break; }
            if (mv.magnitude < 0.03f) { if (++enc >= 5) break; } else enc = 0;
            if (Vector3.Dot(p - p0, -d) > maxD) break;
          }
          if (achou != null) { nA++; unAtr.Add(Caminho(u)); sb.AppendLine($"ATRAVESSA\t{Caminho(u)}\t{achou}\tdir{k*22.5f:F0}\toff{off:F2}\t({onde.x:F2};{onde.y:F2};{onde.z:F2})"); }
        }
      }
      foreach (var tg in temps) Object.DestroyImmediate(tg);
      if ((System.DateTime.Now - t0).TotalSeconds > 250) { sb.AppendLine($"PAROU_TEMPO em {ui}"); break; }
    }
    } finally { Object.DestroyImmediate(go); Physics.IgnoreLayerCollision(9, TL, ign); }
    var nomeArq = PASTA + "atravessa/" + grupo.Replace("/", "_").Replace("*", "") + $"_{ini}.txt";
    System.IO.Directory.CreateDirectory(PASTA + "atravessa");
    var cab = $"grupo={grupo} unidades={unids.Count} testadas={nU} sondas={nS} ATRAVESSA={nA} unidades_com_falha={unAtr.Count} t={(System.DateTime.Now - t0).TotalSeconds:F0}s";
    System.IO.File.WriteAllText(nomeArq, cab + "\n" + sb);
    return cab;
  }
}
