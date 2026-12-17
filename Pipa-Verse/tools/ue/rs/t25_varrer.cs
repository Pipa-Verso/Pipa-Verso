// T25 (21/10): varre a cidade com raios verticais (passo 1 m) e lista superfícies inclinadas (8..60%) por objeto — achar "morros"
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  Physics.SyncTransforms();
  var sb = new StringBuilder(); var cont = new Dictionary<string,int>(); var caixa = new Dictionary<string,Vector4>();
  for (float x = -700; x <= 900; x += 1f) for (float z = -700; z <= 900; z += 1f) {
    if (!Physics.Raycast(new Vector3(x, 200, z), Vector3.down, out var h, 400f, ~0, QueryTriggerInteraction.Ignore)) continue;
    float incl = Mathf.Sqrt(1 - h.normal.y * h.normal.y) / Mathf.Max(0.01f, h.normal.y);
    if (incl < 0.08f || incl > 0.7f) continue;
    var tr = h.collider.transform; string n = tr.name; if (tr.parent) n = tr.parent.name + "/" + n;
    cont[n] = cont.TryGetValue(n, out var c) ? c + 1 : 1;
    var b = caixa.TryGetValue(n, out var v) ? v : new Vector4(1e9f, -1e9f, 1e9f, -1e9f);
    caixa[n] = new Vector4(Mathf.Min(b.x, x), Mathf.Max(b.y, x), Mathf.Min(b.z, z), Mathf.Max(b.w, z));
    sb.Append($"{x};{z};{h.point.y:F2};{incl:F3};{n}\n");
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T25_rampa/varredura_inclinadas.csv", sb.ToString());
  return string.Join("\n", cont.OrderByDescending(k => k.Value).Take(80).Select(k => $"{k.Value} {k.Key} x[{caixa[k.Key].x},{caixa[k.Key].y}] z[{caixa[k.Key].z},{caixa[k.Key].w}]"));
}}
