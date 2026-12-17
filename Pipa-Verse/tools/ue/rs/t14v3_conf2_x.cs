using UnityEngine; using System.Linq; using System.Text; using UnityEditor;
public static class Script { public static string Run() {
  var sb = new StringBuilder(); int ok = 0, falta = 0, nf = 0;
  foreach (var l in System.IO.File.ReadAllLines("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T14_preso_predios/antes/colisores_convertidos.txt")) {
    var p = l.Split('\t'); var go = GameObject.Find(p[0]); if (!go) { nf++; if (nf < 6) sb.Append("NAOACHOU " + p[0] + " | "); continue; }
    var mc = go.GetComponents<MeshCollider>().ElementAtOrDefault(int.Parse(p[1]));
    if (mc && mc.sharedMesh && mc.sharedMesh.name.EndsWith("_T14dupla") && !mc.convex) ok++; else { falta++; if (falta < 6) sb.Append($"FALTA {p[0]} mesh={(mc && mc.sharedMesh ? mc.sharedMesh.name : "null")} cvx={(mc ? mc.convex : false)} | "); }
  }
  return $"ok={ok} falta={falta} nao_achou={nf} " + sb.ToString().Replace("\"","'");
}}
