// 12/11/2026 t20 (sombra/malha no chão da Alameda do Parque). Em Play ou fora: ARG "x0;z0;x1;z1" -> lista renderers ativos de CHÃO
// (bounds.max.y < 1 m) que cruzam a caixa, duplicatas (mesma malha e mesma caixa ±3 cm) e quem faz sombra até 20 m de altura.
// Grava tools/agentes_12-11/t20_sombra_chao/sonda_<tag>.txt
using UnityEngine; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var a = "@ARG@".Split(';'); var ci = System.Globalization.CultureInfo.InvariantCulture; float F(int i) => float.Parse(a[i], ci);
  var caixa = new Bounds(); caixa.SetMinMax(new Vector3(F(0), -2f, F(1)), new Vector3(F(2), 25f, F(3)));
  string Cam(Transform t){ var s=t.name; var p=t; while(p.parent){p=p.parent; s=p.name+"/"+s;} return s; }
  var sb = new StringBuilder(); var chao = new List<Renderer>(); int somb = 0;
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
    if (!r.enabled || !r.bounds.Intersects(caixa)) continue;
    var mf = r.GetComponent<MeshFilter>(); string mn = mf && mf.sharedMesh ? mf.sharedMesh.name : (r is SkinnedMeshRenderer s ? "skin:" + (s.sharedMesh ? s.sharedMesh.name : "") : r.GetType().Name);
    if (r.bounds.max.y < 1f) { chao.Add(r); sb.AppendLine($"CHAO {Cam(r.transform)} | {mn} | b={r.bounds.min:F2}..{r.bounds.max:F2} | sombra={r.shadowCastingMode} recebe={r.receiveShadows} mats={string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "null"))}"); }
    else if (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) { somb++; sb.AppendLine($"SOMBRA {Cam(r.transform)} | {mn} | b={r.bounds.min:F2}..{r.bounds.max:F2} | {r.shadowCastingMode}"); }
  }
  var dups = new StringBuilder(); var todos = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(r => r.enabled && r.bounds.Intersects(caixa)).ToList();
  for (int i = 0; i < todos.Count; i++) for (int k = i + 1; k < todos.Count; k++) {
    var x = todos[i]; var y = todos[k];
    if ((x.bounds.center - y.bounds.center).magnitude < 0.03f && (x.bounds.size - y.bounds.size).magnitude < 0.03f) dups.AppendLine($"DUP {Cam(x.transform)}  ==  {Cam(y.transform)}"); }
  var path = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t20_sombra_chao/sonda_" + a[4] + ".txt";
  System.IO.File.WriteAllText(path, dups.ToString() + sb.ToString());
  return $"chao={chao.Count} sombra={somb} dups={dups.ToString().Split('\n').Length - 1} -> {path}";
} }
