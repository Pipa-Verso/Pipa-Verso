// o12h: confere normais/cores das malhas low poly importadas
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var s = new System.Text.StringBuilder();
  foreach (var n in new[] { "Arbusto_A", "Vinca_vermelha" }) {
    var m = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/PipaVerse/Cenario/PlantasPraca/LowPoly/" + n + "_LowPoly_malha.asset");
    var nr = m.normals; var cs = m.colors; int neg = nr.Count(v => v.y < 0); int nan = nr.Count(v => float.IsNaN(v.x) || v.sqrMagnitude < 0.5f);
    s.Append($"{n}: v={m.vertexCount} normais={nr.Length} y<0={neg} ruins={nan} ymed={nr.Average(v => v.y):F2} cores={cs.Length} uv2={m.uv2.Length} tang={m.tangents.Length} | ");
  }
  return s.ToString(); } }
