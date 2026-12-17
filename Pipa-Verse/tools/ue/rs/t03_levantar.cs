using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
// 21/10 T03: levantamento (só leitura) dos pisos com textura Concrete044C / Rua_Calcada_Vila / calcada_obj da Vila e rampas LN
public static class Script { public static string Run() {
  var o = new System.Text.StringBuilder();
  string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  bool TemConc(Material m) { if (!m) return false; if (m.name.Contains("Calcada_Vila") || m.name.Contains("Concrete044")) return true;
    foreach (var pn in new[]{"_BaseMap","_MainTex","_BumpMap","_MaskMap"}) { if (!m.HasProperty(pn)) continue; var t = m.GetTexture(pn); if (t && t.name.Contains("Concrete044")) return true; } return false; }
  var alvos = new List<Renderer>();
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    var p = P(r.transform);
    bool porNome = p.Contains("Vila_Mapa_ChaoIrregular/calcada_obj") || p.Contains("Rampa_LN_Sul_Calcada");
    bool porTex = r.sharedMaterials.Any(TemConc);
    bool porMalha = false; var mf = r.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh) { var ap = AssetDatabase.GetAssetPath(mf.sharedMesh); porMalha = ap.Contains("Malhas_piso_calcada"); }
    if (porNome || porTex || porMalha) alvos.Add(r);
  }
  o.AppendLine("alvos: " + alvos.Count);
  foreach (var r in alvos) {
    var mf = r.GetComponent<MeshFilter>(); var b = r.bounds; var col = r.GetComponent<Collider>();
    o.AppendLine(P(r.transform) + " | ativo=" + r.gameObject.activeInHierarchy + " mats=" + string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "null")) +
      " | malha=" + (mf && mf.sharedMesh ? AssetDatabase.GetAssetPath(mf.sharedMesh) + ":" + mf.sharedMesh.name : "-") + " | col=" + (col ? col.GetType().Name : "nenhum") +
      " | b.min=" + b.min.ToString("F2") + " b.max=" + b.max.ToString("F2") + " filhos=" + r.transform.childCount);
    MeshCollider tmp = null; if (!col && mf && mf.sharedMesh) { tmp = r.gameObject.AddComponent<MeshCollider>(); tmp.sharedMesh = mf.sharedMesh; tmp.hideFlags = HideFlags.DontSave; Physics.SyncTransforms(); }
    // raios: grade 5x5 dentro do bounds; o que existe embaixo (todas as superfícies)
    int nOk = 0, nTot = 0, nBuraco = 0; float maxDeg = 0; var sobs = new Dictionary<string,int>();
    for (int i = 0; i < 7; i++) for (int j = 0; j < 7; j++) {
      float x = Mathf.Lerp(b.min.x, b.max.x, (i + 0.5f) / 7f), z = Mathf.Lerp(b.min.z, b.max.z, (j + 0.5f) / 7f);
      var hits = Physics.RaycastAll(new Vector3(x, b.max.y + 5, z), Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).ToArray();
      // está sobre o objeto? (o raio bate no próprio colisor ou o objeto cobre o ponto pela malha)
      var proprio = hits.FirstOrDefault(h => h.collider.transform == r.transform || h.collider.transform.IsChildOf(r.transform));
      if (proprio.collider == null) continue; nTot++;
      var baixo = hits.Where(h => !(h.collider.transform == r.transform || h.collider.transform.IsChildOf(r.transform)) && h.point.y < proprio.point.y + 0.6f).OrderBy(h => Mathf.Abs(h.point.y - proprio.point.y)).FirstOrDefault();
      if (baixo.collider == null) { nBuraco++; continue; }
      var d = proprio.point.y - baixo.point.y; maxDeg = Mathf.Max(maxDeg, Mathf.Abs(d)); var nm = P(baixo.collider.transform);
      sobs[nm] = (sobs.TryGetValue(nm, out var c) ? c : 0) + 1; if (Mathf.Abs(d) < 0.15f) nOk++;
    }
    if (tmp) Object.DestroyImmediate(tmp);
    o.AppendLine("   raios sobre o objeto=" + nTot + " chão embaixo (|dy|<0,15)=" + nOk + " sem nada embaixo=" + nBuraco + " maior dy=" + maxDeg.ToString("F3") + " | embaixo: " + string.Join("; ", sobs.Select(kv => kv.Key + " x" + kv.Value)));
  }
  return o.ToString(); }}
