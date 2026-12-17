// T08 integração 22/10 — SÓ LÊ: estado dos 1172 objetos antigos + chão por raio + flags de static das vizinhas
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.IO; using System.Globalization;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: play/compilando";
  var CI = CultureInfo.InvariantCulture; const string RAIZ = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T08_flores_lowpoly/";
  var linhas = File.ReadAllLines(RAIZ + "antes/plantas_lowpoly_posicoes.csv").Skip(1).Select(l => l.Split(';')).ToList();
  var porCaminho = new Dictionary<string, List<GameObject>>();
  foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { var c = Cam(t); if (!porCaminho.TryGetValue(c, out var l)) porCaminho[c] = l = new List<GameObject>(); l.Add(t.gameObject); }
  var sb = new System.Text.StringBuilder(); sb.AppendLine("caminho;mesh;achado;dup;filhos;static;layer;col;pivo_y;rmin_y;rmax_y;chao_y;chao_obj;sobe_lado");
  var hist = new Dictionary<string, int>(); var flags = new Dictionary<string, int>(); int falta = 0, dup = 0, comFilho = 0, comCol = 0, semChao = 0;
  var tipos = new Dictionary<string, List<float>>();
  foreach (var c in linhas) {
    if (!porCaminho.TryGetValue(c[7], out var gl)) { falta++; sb.AppendLine(c[7] + ";" + c[0] + ";0"); continue; }
    var go = gl.FirstOrDefault(g => g.GetComponent<MeshFilter>() && g.GetComponent<MeshFilter>().sharedMesh && g.GetComponent<MeshFilter>().sharedMesh.name == c[0]);
    if (gl.Count > 1) dup++;
    if (!go) { falta++; sb.AppendLine(c[7] + ";" + c[0] + ";0;" + gl.Count); continue; }
    var r = go.GetComponent<MeshRenderer>(); var b = r.bounds; var cols = go.GetComponents<Collider>(); if (cols.Length > 0) comCol++; if (go.transform.childCount > 0) comFilho++;
    var fl = GameObjectUtility.GetStaticEditorFlags(go).ToString(); flags.TryGetValue(fl, out var q); flags[fl] = q + 1;
    // chão: RaycastAll de cima, ignorando o próprio e qualquer planta/árvore
    float chao = float.NaN; string obj = "-"; float maxLado = 0;
    var amostras = new List<float>();
    foreach (var off in new[] { Vector3.zero, new Vector3(0.35f,0,0), new Vector3(-0.35f,0,0), new Vector3(0,0,0.35f), new Vector3(0,0,-0.35f) }) {
      var o = new Vector3(go.transform.position.x, b.max.y + 4f, go.transform.position.z) + off;
      var hits = Physics.RaycastAll(o, Vector3.down, 30f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).ToList();
      var h0 = hits.FirstOrDefault(h => !Planta(h.collider.transform));
      if (h0.collider) { amostras.Add(h0.point.y); if (off == Vector3.zero) { chao = h0.point.y; obj = Cam(h0.collider.transform); } }
    }
    if (amostras.Count > 0) maxLado = amostras.Max() - amostras.Min(); else semChao++;
    var k = obj == "-" ? "-" : string.Join("/", obj.Split('/').Take(3)); hist.TryGetValue(k, out var qq); hist[k] = qq + 1;
    if (!tipos.TryGetValue(c[0], out var tl)) tipos[c[0]] = tl = new List<float>(); if (!float.IsNaN(chao)) tl.Add(b.min.y - chao);
    sb.AppendLine(string.Join(";", c[7], c[0], 1, gl.Count, go.transform.childCount, fl, go.layer, cols.Length, go.transform.position.y.ToString("F3", CI), b.min.y.ToString("F3", CI), b.max.y.ToString("F3", CI), chao.ToString("F3", CI), obj, maxLado.ToString("F3", CI)));
  }
  File.WriteAllText(RAIZ + "antes_integracao/sonda_antigas.csv", sb.ToString());
  // vizinhas: static flags dos outros renderers de Bairro_Praca / Bairro_Parque
  var viz = new Dictionary<string, int>();
  foreach (var bn in new[] { "ReeloCityBairros/Bairro_Praca", "ReeloCityBairros/Bairro_Parque" })
    if (porCaminho.TryGetValue(bn, out var bl)) foreach (Transform ch in bl[0].transform) { if (!ch.GetComponent<MeshRenderer>() || ch.name.StartsWith("Arbusto")) continue; var f = bn.Split('_')[1] + ":" + GameObjectUtility.GetStaticEditorFlags(ch.gameObject); viz.TryGetValue(f, out var z); viz[f] = z + 1; }
  return $"linhas={linhas.Count} falta={falta} dupCaminho={dup} comFilho={comFilho} comColisor={comCol} semChao={semChao}\nflags antigas: " + string.Join(" | ", flags.Select(x => x.Key + "=" + x.Value)) +
    "\nflags vizinhas: " + string.Join(" | ", viz.Select(x => x.Key + "=" + x.Value)) + "\nchão atingido: " + string.Join(" | ", hist.OrderByDescending(x => x.Value).Take(15).Select(x => x.Key + "=" + x.Value)) +
    "\n(min_y renderer - chão) por tipo: " + string.Join(" | ", tipos.Select(x => x.Key + $" n={x.Value.Count} min={x.Value.DefaultIfEmpty().Min():F3} med={(x.Value.Count>0?x.Value.Average():0):F3} max={x.Value.DefaultIfEmpty().Max():F3}"));
}
  static bool Planta(Transform t) { for (; t; t = t.parent) { var n = t.name; if (n.StartsWith("Arbusto") || n.Contains("Arvore") || n.Contains("Palmeira") || n.StartsWith("LIB_")) return true; } return false; }
  static string Cam(Transform t) { var l = new List<string>(); for (; t; t = t.parent) l.Insert(0, t.name); return string.Join("/", l); }
}
