// 20/10/2026 bug cabelo: põe o avatar de teste na frente da câmera (só o rosto/cabelo enquadrado)
using UnityEngine;
public static class Script { public static string Run() {
  var g = GameObject.Find("TesteCabeloTroca"); var c = Camera.main; if (!g || !c) return "sem avatar/camera";
  var f = c.transform.forward; f.y = 0; f.Normalize();
  g.transform.position = c.transform.position + f * 0.9f - Vector3.up * 1.55f;
  g.transform.rotation = Quaternion.LookRotation(-f, Vector3.up) * Quaternion.Euler(0, 35, 0);
  foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;
  return "frente " + g.transform.position; } }
