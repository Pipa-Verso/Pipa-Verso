using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  static string Cam(Transform t){ string s=t.name; for(var p=t.parent;p;p=p.parent) s=p.name+"/"+s; return s; }
  public static string Run() { var sb = new StringBuilder(); var leg = new Dictionary<string,char>(); string cs="ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
    for (float z = 170; z >= -60; z -= 2f) { for (float x = 925; x <= 1000; x += 1f) { char ch=' ';
      if (Physics.Raycast(new Vector3(x,150,z), Vector3.down, out var h, 300, ~0, QueryTriggerInteraction.Ignore)) { var n = Cam(h.collider.transform); n = n.Contains("CasasNovas/") ? "CASA" : n.Replace("ReeloCityBairros/","");
        if (!leg.TryGetValue(n, out ch)) { ch = cs[leg.Count % cs.Length]; leg[n]=ch; } }
      sb.Append(ch); } sb.AppendLine(" " + z); }
    foreach (var kv in leg) sb.AppendLine(kv.Value + " = " + kv.Key);
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T07_quadra_vazia/v2/mapa_leste.txt", sb.ToString()); return "ok"; } }
