using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  var c = GameObject.Find("ReeloCityBairros"); var a = c.transform.Find("AberturasInstanciadas"); if (a) Object.DestroyImmediate(a.gameObject);
  var q = c.transform.Find("CasasQuadrasNovas"); if (q) Object.DestroyImmediate(q.gameObject); return "ok";
} }
