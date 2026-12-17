// [20/10/2026] T6 — varre a Laje Nova (só leitura): todo Renderer ativo cujo centro cai na região da Laje (x -200..180, z 190..460)
// grava uma linha por renderer em tools/agentes_20-10/T6_laje_lixo/varredura.tsv (caminho, malha, verts, tris, bounds, materiais, colisor)
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var I = System.Globalization.CultureInfo.InvariantCulture; var sb = new System.Text.StringBuilder();
  sb.Append("caminho\tmalha\tverts\ttris\tcx\tcy\tcz\tsx\tsy\tsz\tmats\tcol\tid\n"); int n = 0;
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
    if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
    var b = r.bounds; var c = b.center; if (c.x < -200 || c.x > 180 || c.z < 190 || c.z > 460) continue;
    string cam = r.name; for (var p = r.transform.parent; p; p = p.parent) cam = p.name + "/" + cam;
    Mesh m = null; var mf = r.GetComponent<MeshFilter>(); if (mf) m = mf.sharedMesh; else if (r is SkinnedMeshRenderer sk) m = sk.sharedMesh;
    int v = m ? m.vertexCount : -1; long tr = 0; if (m) for (int s = 0; s < m.subMeshCount; s++) tr += m.GetIndexCount(s) / 3;
    var mats = string.Join(",", r.sharedMaterials.Select(x => x ? x.name : "NULL"));
    var col = r.GetComponent<Collider>() ? 1 : 0;
    sb.Append(string.Join("\t", cam.Replace("\t", " "), m ? m.name : "SEM", v, tr, c.x.ToString("F3", I), c.y.ToString("F3", I), c.z.ToString("F3", I), b.size.x.ToString("F3", I), b.size.y.ToString("F3", I), b.size.z.ToString("F3", I), mats, col, r.gameObject.GetInstanceID())); sb.Append("\n"); n++;
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T6_laje_lixo/varredura.tsv", sb.ToString());
  return "renderers " + n;
} }
