using UnityEngine; using System.Text;
// T12: só leitura — topo do vão de cada porta (raio para cima no plano da porta) e varredura em altura
public static class Script { public static string Run() { var s = new StringBuilder();
  foreach (var x in new[]{767.0f,770.0f,773.0f}) foreach (var z in new[]{101.4f,101.6f,101.8f}) { s.Append($"x{x} z{z}: "); s.Append(Physics.Raycast(new Vector3(x,2.45f,z),Vector3.up,out var h,5f,~0,QueryTriggerInteraction.Ignore)?$"topo {h.point.y:F3} {h.collider.name}\n":"sem topo\n"); }
  foreach (var y in new[]{2.5f,2.7f,2.9f,3.1f,3.3f}) { s.Append($"y{y}: "); foreach (var x in new[]{767.0f,770.0f,773.0f}) s.Append(Physics.Raycast(new Vector3(x,y,100.2f),Vector3.forward,out var h,3f,~0,QueryTriggerInteraction.Ignore)?$"{h.collider.name}@{h.point.z:F2} ":"LIVRE "); s.Append("\n"); }
  return s.ToString(); } }
