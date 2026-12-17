using UnityEngine;
public static class Script { public static bool RETIRAR = true; public static string Run() {
var sb = new System.Text.StringBuilder();
var caixas = new System.Collections.Generic.List<UnityEngine.BoxCollider>();
foreach (UnityEngine.Transform t in UnityEngine.GameObject.Find("Colisao").transform) { var b = t.GetComponent<UnityEngine.BoxCollider>(); if (b != null && b.bounds.size.y < 30) caixas.Add(b); }
int total = 0, ruins = 0; float pior = 0; string qual = "";
foreach (UnityEngine.Transform v in UnityEngine.GameObject.Find("Vasos").transform) {
  if (!v.gameObject.activeInHierarchy) continue; total++;
  float pen = 0;
  foreach (var mf in v.GetComponentsInChildren<UnityEngine.MeshFilter>()) {
    if (mf.name.ToLower().Contains("vaso") || mf.name == "terra") continue;
    var M = mf.transform.localToWorldMatrix; var vs = mf.sharedMesh.vertices;
    for (int i = 0; i < vs.Length; i++) { var w = M.MultiplyPoint3x4(vs[i]);
      foreach (var b in caixas) { if (!b.bounds.Contains(w)) continue; var l = b.transform.InverseTransformPoint(w) - b.center; var h = b.size * 0.5f;
        float d = UnityEngine.Mathf.Min(h.x - UnityEngine.Mathf.Abs(l.x), h.y - UnityEngine.Mathf.Abs(l.y), h.z - UnityEngine.Mathf.Abs(l.z)); if (d > pen) pen = d; } } }
  if (pen > 0.002f) { ruins++; if (RETIRAR) v.gameObject.SetActive(false); if (pen > pior) { pior = pen; qual = v.name + " @" + v.position.ToString("F1"); } }
}
var nomes = new System.Collections.Generic.HashSet<string>(); foreach (UnityEngine.Transform v in UnityEngine.GameObject.Find("Vasos").transform) foreach (var mf in v.GetComponentsInChildren<UnityEngine.MeshFilter>()) nomes.Add(mf.name + ":" + mf.sharedMesh.name);
return "vasos " + total + " com_folha_na_parede " + ruins + " pior " + (pior*100).ToString("F1") + "cm " + qual + " | partes: " + string.Join(",", nomes);

} }
