// [20/10/2026] T14 — só leitura: triângulos (mundo) dos pisos de rua na Rua do Pátio, x -25..110, z 295..350 -> T14/tris.txt
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  string[] alvos = { "MalhaViaria/Asfalto_Rua_do_Patio", "MalhaViaria/Calcada_Rua_do_Patio", "MalhaViaria/Asfalto_Rampa_Direita", "MalhaViaria/Calcada_Rampa_Direita",
    "MalhaViaria/Asfalto_LN_Rua_Media", "MalhaViaria/Calcada_LN_Rua_Media", "MalhaViaria/Asfalto_LN_Rampa_S", "MalhaViaria/Calcada_LN_Rampa_S", "MalhaViaria/Calcadas", "MalhaViaria/Asfalto",
    "MalhaViaria/Preenchimento_frestas", "Bairro_LajeNova/Asfalto", "Bairro_LajeNova/Calcadas", "Bairro_LajeNova/Patio_Festival_Piso", "Bairro_LajeNova/Patamar_Medio", "MalhaViaria/Quadras_novas_lotes" };
  var I = System.Globalization.CultureInfo.InvariantCulture; var sb = new System.Text.StringBuilder(); var raiz = GameObject.Find("ReeloCityBairros").transform; int n = 0;
  foreach (var a in alvos) { var t = raiz.Find(a); if (!t) { sb.Append("#FALTA " + a + "\n"); continue; }
    var m = t.GetComponent<MeshFilter>().sharedMesh; var V = m.vertices; var M = t.localToWorldMatrix;
    for (int s = 0; s < m.subMeshCount; s++) { var T = m.GetTriangles(s);
      for (int i = 0; i < T.Length; i += 3) { var p0 = M.MultiplyPoint3x4(V[T[i]]); var p1 = M.MultiplyPoint3x4(V[T[i + 1]]); var p2 = M.MultiplyPoint3x4(V[T[i + 2]]);
        var c = (p0 + p1 + p2) / 3; if (c.x < -25 || c.x > 110 || c.z < 295 || c.z > 350) continue;
        sb.Append(a).Append(' ').Append(s); foreach (var p in new[] { p0, p1, p2 }) sb.Append(' ').Append(p.x.ToString("F3", I)).Append(' ').Append(p.y.ToString("F3", I)).Append(' ').Append(p.z.ToString("F3", I)); sb.Append('\n'); n++; } } }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T14/tris.txt", sb.ToString());
  return "tris " + n;
} }
