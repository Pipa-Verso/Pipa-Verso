// perfil transversal da LN_R1_Q2_4 (LOD0 atual e original) em x = ARG: vértices (z,y,sub) ordenados por z, |x-ARG|<0,15
using UnityEngine; using UnityEditor; using System.Linq; using System.Globalization;
public static class Script { public static string Run() { float X = float.Parse("@ARG@", CultureInfo.InvariantCulture);
  var g0 = GameObject.Find("ReeloCityBairros/MalhaViaria/LN_R1_Ruas/LN_R1_Q2_4/LN_R1_Q2_4_LOD0"); var W = g0.transform.localToWorldMatrix; string r = "";
  foreach (var m in new[]{ g0.GetComponent<MeshFilter>().sharedMesh, AssetDatabase.LoadAssetAtPath<Mesh>("Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/LN_R1/LN_R1_Q2_4_LOD0.asset") }) {
    var v = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray(); r += m.name + ": ";
    for (int s = 0; s < m.subMeshCount; s++) foreach (var i in m.GetIndices(s).Distinct().Where(i => Mathf.Abs(v[i].x - X) < 0.15f).OrderBy(i => v[i].z)) r += $"s{s}({v[i].z:F2},{v[i].y:F2}) ";
    r += " || "; }
  return r; } }
