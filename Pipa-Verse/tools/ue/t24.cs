var sb = new System.Text.StringBuilder();
float Chao(UnityEngine.Vector3 p) { float best = float.NaN; foreach (var h in UnityEngine.Physics.RaycastAll(p + UnityEngine.Vector3.up * 1.0f, UnityEngine.Vector3.down, 2.0f)) if (h.collider.transform.IsChildOf(UnityEngine.GameObject.Find("ChaoIrregular").transform)) { if (float.IsNaN(best) || h.point.y > best) best = h.point.y; } return best; }
void Grupo(string nome, UnityEngine.Transform raiz, float raio) {
  float pior = 0; string qual = ""; int n = 0;
  foreach (UnityEngine.Transform t in raiz) {
    var rs = t.GetComponentsInChildren<UnityEngine.Renderer>(); if (rs.Length == 0) continue;
    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    var c = b.center; float baseY = b.min.y;
    foreach (var o in new[]{ UnityEngine.Vector3.zero, new UnityEngine.Vector3(raio,0,0), new UnityEngine.Vector3(-raio,0,0), new UnityEngine.Vector3(0,0,raio), new UnityEngine.Vector3(0,0,-raio) }) {
      float y = Chao(new UnityEngine.Vector3(c.x, baseY, c.z) + o); if (float.IsNaN(y)) continue; n++;
      float d = y - baseY; if (System.Math.Abs(d) > System.Math.Abs(pior)) { pior = d; qual = t.name + " @" + c.ToString("F1"); } } }
  sb.AppendLine(nome + ": amostras=" + n + " pior(chao-base)=" + (pior*100).ToString("F2") + " cm " + qual);
}
Grupo("vasos", UnityEngine.GameObject.Find("Vasos").transform, 0.3f);
Grupo("modelos", UnityEngine.GameObject.Find("ModelosCenario").transform, 0.2f);
return sb.ToString();
