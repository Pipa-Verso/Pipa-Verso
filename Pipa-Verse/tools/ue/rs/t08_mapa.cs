using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Text;
// T08 21/10: só LÊ. Mapeia arbustos/flores/plantas e conta vértices das malhas.
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  var rx = new System.Text.RegularExpressions.Regex("(?i)(arbust|bush|flor|moita|shrub|planta|plant|folh|canteiro|jardin|grama_alta|sebe|hedge|petal|ixora|hibisc|samambaia|palm|monstera|strelitz|dypsis|vaso)");
  var grupos = new Dictionary<string, (int n, int vmin, int vmax, string mesh, string ex, string mat)>();
  foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    var t = mf.transform; string cam = ""; bool hit = false; var p = t; int d=0;
    while (p != null && d < 4) { if (rx.IsMatch(p.name)) hit = true; p = p.parent; d++; }
    if (mf.sharedMesh != null && rx.IsMatch(mf.sharedMesh.name)) hit = true;
    if (!hit) continue;
    var m = mf.sharedMesh; int v = m ? m.vertexCount : -1;
    var r = mf.GetComponent<Renderer>(); string mat = r && r.sharedMaterial ? r.sharedMaterial.name : "-";
    string nome = System.Text.RegularExpressions.Regex.Replace(t.name, "[0-9_.]+$", "");
    string pai = t.parent ? System.Text.RegularExpressions.Regex.Replace(t.parent.name, "[-0-9_.]+$", "") : "";
    string k = pai + "/" + nome + " | mesh=" + (m ? m.name : "null");
    if (!grupos.ContainsKey(k)) grupos[k] = (0, int.MaxValue, 0, m ? m.name : "", Caminho(t) + " @" + t.position.ToString("F1"), mat);
    var g = grupos[k]; grupos[k] = (g.n + 1, Mathf.Min(g.vmin, v), Mathf.Max(g.vmax, v), g.mesh, g.ex, g.mat);
  }
  foreach (var kv in grupos.OrderBy(x => x.Value.vmin)) sb.AppendLine($"{kv.Value.n}x v={kv.Value.vmin}-{kv.Value.vmax} mat={kv.Value.mat} :: {kv.Key} :: ex {kv.Value.ex}");
  var f = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T08_flores_lowpoly/mapa_plantas.txt";
  System.IO.File.WriteAllText(f, sb.ToString()); return "grupos=" + grupos.Count + " -> " + f;
}
static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
}
