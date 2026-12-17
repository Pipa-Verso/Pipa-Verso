// T15: dump (leitura) — vértices/tris mundo da Rampa_Guarda_corpos atual e original, escadas
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.IO;
public static class Script { public static string Run() {
  var D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T15_mureta/dump/";
  var raiz = GameObject.Find("ReeloCityBairros/Bairro_LajeNova").transform; var sb = new StringBuilder();
  void Dump(Mesh m, Transform t, string nome) { var w = new StringBuilder(); foreach (var v in m.vertices) { var p = t.TransformPoint(v); w.Append($"v {p.x:F4} {p.y:F4} {p.z:F4}\n"); }
    for (int s = 0; s < m.subMeshCount; s++) { var T = m.GetTriangles(s); for (int i = 0; i < T.Length; i += 3) w.Append($"f {T[i]} {T[i+1]} {T[i+2]} {s}\n"); }
    File.WriteAllText(D + nome + ".txt", w.ToString()); sb.Append(nome + " v" + m.vertexCount + "; "); }
  var tr = raiz.Find("Rampa_Guarda_corpos"); Dump(tr.GetComponent<MeshFilter>().sharedMesh, tr, "rampa_atual");
  Dump(AssetDatabase.LoadAssetAtPath<Mesh>("Assets/PipaVerse/Cenario/ReeloCity/Recortes/Rampa_Guarda_corpos_af2.asset"), tr, "rampa_af2");
  foreach (var n in new[] { "Escada_Laje", "Escadaria_Leste" }) { var t = raiz.Find(n); var mf = t.GetComponent<MeshFilter>(); Dump(mf.sharedMesh, t, n);
    sb.Append($"{n}: pos {t.position:F2} rot {t.eulerAngles:F1} esc {t.lossyScale:F2} mesh {mf.sharedMesh.name} {AssetDatabase.GetAssetPath(mf.sharedMesh)} sub {mf.sharedMesh.subMeshCount} mats {string.Join(",", t.GetComponent<MeshRenderer>().sharedMaterials.Select(x => x ? x.name : "null"))} col {(t.GetComponent<MeshCollider>() ? "mesh" : "-")} filhos {t.childCount}; ");
    foreach (Transform c in t) sb.Append(" filho " + c.name); }
  sb.Append(" rampa mats " + string.Join(",", tr.GetComponent<MeshRenderer>().sharedMaterials.Select(x => x.name)));
  return sb.ToString(); } }
