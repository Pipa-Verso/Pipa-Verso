using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var o = new System.Text.StringBuilder();
  string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  foreach (var mn in new[]{"Rua_Calcada","Rua_Calcada_LajeNova","Rua_Calcada_Vila","LN_degrau"}) {
    var g = AssetDatabase.FindAssets(mn + " t:Material"); foreach (var gg in g) { var ap = AssetDatabase.GUIDToAssetPath(gg); var m = AssetDatabase.LoadAssetAtPath<Material>(ap); if (m.name != mn) continue;
      o.AppendLine("MAT " + ap + " base=" + (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? AssetDatabase.GetAssetPath(m.GetTexture("_BaseMap")) : "-")); } }
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    var p = P(r.transform); var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
    if (!AssetDatabase.GetAssetPath(mf.sharedMesh).Contains("Malhas_piso_calcada") && !p.Contains("Rampa_LN_Sul")) continue;
    var mc = r.GetComponent<MeshCollider>();
    o.AppendLine(p + " verts=" + mf.sharedMesh.vertexCount + " colMesh=" + (mc && mc.sharedMesh ? AssetDatabase.GetAssetPath(mc.sharedMesh) + ":" + mc.sharedMesh.name + " v=" + mc.sharedMesh.vertexCount + " cb=" + mc.bounds.min.ToString("F2") + "-" + mc.bounds.max.ToString("F2") + " en=" + mc.enabled : "-") + " pos=" + r.transform.position.ToString("F2"));
    if (mc && mc.sharedMesh && mf.sharedMesh.vertexCount == 0) {
      var b = mc.bounds; int tot = 0, ok = 0, bur = 0; float md = 0; var sob = new Dictionary<string,int>();
      for (int i = 0; i < 7; i++) for (int j = 0; j < 7; j++) {
        float x = Mathf.Lerp(b.min.x, b.max.x, (i + .5f) / 7f), z = Mathf.Lerp(b.min.z, b.max.z, (j + .5f) / 7f);
        var hs = Physics.RaycastAll(new Vector3(x, b.max.y + 5, z), Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore);
        var pr = hs.FirstOrDefault(h => h.collider == mc); if (!pr.collider) continue; tot++;
        var bx = hs.Where(h => h.collider != mc && h.point.y < pr.point.y + .6f).OrderBy(h => Mathf.Abs(h.point.y - pr.point.y)).FirstOrDefault();
        if (!bx.collider) { bur++; continue; } var d = pr.point.y - bx.point.y; md = Mathf.Max(md, Mathf.Abs(d)); if (Mathf.Abs(d) < .15f) ok++; var nm = P(bx.collider.transform); sob[nm] = (sob.TryGetValue(nm, out var c) ? c : 0) + 1; }
      o.AppendLine("   (colisor) raios=" + tot + " chão |dy|<0,15=" + ok + " sem nada=" + bur + " maior dy=" + md.ToString("F3") + " | " + string.Join("; ", sob.Select(kv => kv.Key + " x" + kv.Value)));
    }
  }
  return o.ToString(); }}
