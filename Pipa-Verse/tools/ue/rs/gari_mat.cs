using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { public static string Run() {
  var g = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).First(m => m.name.Contains("Gari varrendo"));
  var vp = g.GetComponent<PipaVerse.VarredorPraca>();
  var vas = (Transform)typeof(PipaVerse.VarredorPraca).GetField("vassoura", BindingFlags.Instance|BindingFlags.NonPublic).GetValue(vp);
  var r = vas.GetComponentInChildren<MeshRenderer>(); var mat = r.sharedMaterial; var s = $"mat {mat.name} shader {mat.shader.name} | ";
  foreach (var n in mat.GetTexturePropertyNames()) { var t = mat.GetTexture(n); if (t) s += $"{n}={t.name}({t.width}) st={mat.GetTextureScale(n)}/{mat.GetTextureOffset(n)}; "; }
  foreach (var n in new[]{"baseColorFactor","_BaseColor","_Color","metallicFactor","roughnessFactor"}) if (mat.HasProperty(n)) s += $"{n}={(n.Contains("Color")||n.Contains("baseColor")? mat.GetColor(n).ToString(): mat.GetFloat(n).ToString())}; ";
  var m = vas.GetComponentInChildren<MeshFilter>().sharedMesh; s += $" uv0 n={m.uv.Length} uvmin={m.uv.Aggregate(Vector2.one*9,(a,b)=>Vector2.Min(a,b))} uvmax={m.uv.Aggregate(Vector2.one*-9,(a,b)=>Vector2.Max(a,b))}";
  return s; } }
