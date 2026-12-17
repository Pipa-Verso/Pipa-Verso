using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { public static string Run() {
  var g = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).First(m => m.name.Contains("Gari varrendo"));
  var vp = g.GetComponent<PipaVerse.VarredorPraca>();
  var vas = (Transform)typeof(PipaVerse.VarredorPraca).GetField("vassoura", BindingFlags.Instance|BindingFlags.NonPublic).GetValue(vp);
  var r = vas.GetComponentInChildren<MeshRenderer>(); var old = r.sharedMaterial; var tex = old.GetTexture("baseColorTexture");
  var sh = Shader.Find("Universal Render Pipeline/Lit"); var m = new Material(sh) { name = "vassoura_gari_lit" };
  m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", 0.25f); m.SetFloat("_Metallic", 0f);
  m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cull", 0f);
  r.sharedMaterial = m; return "lit " + (sh != null) + " tex " + (tex ? tex.name + " fmt " + tex.graphicsFormat : "null"); } }
