// T15 (28/10): SÓ LEITURA — caixa de cada etapa da Bancada no referencial dos pés de LUGAR_OFICINA (x direita, y cima, z frente; frente = -X)
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var l = new List<string>();
  var pf = Resources.Load<GameObject>("PipaRealista/Pipa_classica_fina_Montagem");
  var T = Matrix4x4.TRS(new Vector3(-22.28f, 0.337f, 46.69f), Quaternion.LookRotation(Vector3.up, Vector3.forward), Vector3.one);
  var lug = new Vector3(-21.70f, -0.08f, 46.70f); var inv = Quaternion.Inverse(Quaternion.LookRotation(Vector3.left, Vector3.up));
  var q = new Dictionary<string,float>{{"Soltas",0.0691f},{"Cruz",0.0704f},{"Armacao",0.0696f},{"Papel",0.0782f},{"Cabresto",0.0752f}};
  foreach (Transform et in pf.transform) {
    var mn = Vector3.one * 99; var mx = -mn; float qd = q.TryGetValue(et.name, out var z) ? z : 0f;
    foreach (var mf in et.GetComponentsInChildren<MeshFilter>(true)) { var M = T * mf.transform.localToWorldMatrix;
      foreach (var v in mf.sharedMesh.vertices) { var w = M.MultiplyPoint3x4(v) + Vector3.down * qd; var p = inv * (w - lug); mn = Vector3.Min(mn, p); mx = Vector3.Max(mx, p); } }
    l.Add($"{et.name} min={mn.x:F3},{mn.y:F3},{mn.z:F3} max={mx.x:F3},{mx.y:F3},{mx.z:F3} ctr={(mn.x+mx.x)/2:F3},{(mn.z+mx.z)/2:F3}");
    foreach (var mf in et.GetComponentsInChildren<MeshFilter>(true)) { var M = T * mf.transform.localToWorldMatrix; var a = Vector3.one * 99; var b = -a;
      foreach (var v in mf.sharedMesh.vertices) { var p = inv * (M.MultiplyPoint3x4(v) + Vector3.down * qd - lug); a = Vector3.Min(a, p); b = Vector3.Max(b, p); }
      l.Add($"   {mf.name} x {a.x:F3}..{b.x:F3} z {a.z:F3}..{b.z:F3} y {a.y:F3}..{b.y:F3}"); }
  }
  return string.Join("\n", l); } }
