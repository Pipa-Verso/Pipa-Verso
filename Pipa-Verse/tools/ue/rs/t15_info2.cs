using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() { var sb = new StringBuilder(); var r = GameObject.Find("ReeloCityBairros/Bairro_LajeNova").transform;
  foreach (var n in new[] { "Calcadas", "Guarda_corpos_T15_bordas", "Guarda_corpos", "Rampa_Guarda_corpos", "Escada_Laje", "Escadaria_Leste" }) { var t = r.Find(n); var mr = t.GetComponent<MeshRenderer>(); var mf = t.GetComponent<MeshFilter>();
    sb.Append($"{n}: mats {string.Join(",", mr.sharedMaterials.Select(m => m.name))} layer {t.gameObject.layer} static {GameObjectUtility.GetStaticEditorFlags(t.gameObject)} mesh {AssetDatabase.GetAssetPath(mf.sharedMesh)}\n"); }
  // escala de UV da calçada
  { var t = r.Find("Calcadas"); var m = t.GetComponent<MeshFilter>().sharedMesh; var V = m.vertices; var U = m.uv; var T = m.GetTriangles(0); var rs = new System.Collections.Generic.List<float>();
    for (int i = 0; i < T.Length && rs.Count < 200; i += 3) { var d = V[T[i + 1]] - V[T[i]]; var du = U[T[i + 1]] - U[T[i]]; if (new Vector2(d.x, d.z).magnitude > 0.3f) rs.Add(du.magnitude / new Vector2(d.x, d.z).magnitude); }
    rs.Sort(); sb.Append($"calçada uv/m mediana {rs[rs.Count / 2]:F3}; "); }
  { var t = r.Find("Guarda_corpos"); var m = t.GetComponent<MeshFilter>().sharedMesh; var V = m.vertices; var U = m.uv; var T = m.GetTriangles(0); var rs = new System.Collections.Generic.List<float>();
    for (int i = 0; i < T.Length && rs.Count < 200; i += 3) { var d = V[T[i + 1]] - V[T[i]]; var du = U[T[i + 1]] - U[T[i]]; if (d.magnitude > 0.2f) rs.Add(du.magnitude / d.magnitude); }
    rs.Sort(); sb.Append($"guarda uv/m mediana {rs[rs.Count / 2]:F3}; "); }
  { var t = r.Find("Rampa_Guarda_corpos"); var m = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/PipaVerse/Cenario/ReeloCity/Recortes/Rampa_Guarda_corpos_af2.asset"); var V = m.vertices; var U = m.uv; var T = m.triangles; var rs = new System.Collections.Generic.List<float>();
    for (int i = 0; i < T.Length && rs.Count < 200; i += 3) { var d = V[T[i + 1]] - V[T[i]]; var du = U[T[i + 1]] - U[T[i]]; if (d.magnitude > 0.2f) rs.Add(du.magnitude / d.magnitude); }
    rs.Sort(); sb.Append($"rampa uv/m mediana {rs[rs.Count / 2]:F3}"); }
  return sb.ToString(); } }
