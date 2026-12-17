using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { public static string Run() {
  var g = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).First(m => m.name.Contains("Gari varrendo"));
  var vp = g.GetComponent<PipaVerse.VarredorPraca>();
  var vas = (Transform)typeof(PipaVerse.VarredorPraca).GetField("vassoura", BindingFlags.Instance|BindingFlags.NonPublic).GetValue(vp);
  var m = vas.GetComponentInChildren<MeshFilter>().sharedMesh; var n0 = m.normals; m.RecalculateNormals(); var n1 = m.normals;
  int opostas = 0; for (int i = 0; i < n0.Length; i++) if (Vector3.Dot(n0[i], n1[i]) < 0) opostas++;
  return $"normais exportadas opostas às recalculadas: {opostas}/{n0.Length}"; } }
