using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { public static string Run() {
  var g = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).First(m => m.name.Contains("Gari varrendo"));
  var vp = g.GetComponent<PipaVerse.VarredorPraca>();
  var vas = (Transform)typeof(PipaVerse.VarredorPraca).GetField("vassoura", BindingFlags.Instance|BindingFlags.NonPublic).GetValue(vp);
  var m = vas.GetComponentInChildren<MeshFilter>().sharedMesh; var uv = m.uv; for (int i = 0; i < uv.Length; i++) uv[i].y = 1f - uv[i].y; m.uv = uv;
  // material antigo de outra vassoura do jogo (mesmo modelo)
  Material velho = null; foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (r.sharedMaterial && r.sharedMaterial.name == "lambert2SG" && !r.transform.IsChildOf(vas)) { velho = r.sharedMaterial; break; }
  if (velho) vas.GetComponentInChildren<MeshRenderer>().sharedMaterial = velho;
  return "uv v invertido; material antigo " + (velho ? "sim" : "não achado"); } }
