// ARG = "x0;x1;z0;z1;passo": mapa do que a vertical acerta primeiro (S=calçada>=0.1, a=asfalto/rua<0.1, g=grama<0, .=nada, P=prédio>0.6)
using UnityEngine; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run() { var a = "@ARG@".Split(';'); float x0=float.Parse(a[0]),x1=float.Parse(a[1]),z0=float.Parse(a[2]),z1=float.Parse(a[3]),p=float.Parse(a[4]);
  var sb = new StringBuilder(); var nomes = new Dictionary<string,int>();
  for (float z = z1; z >= z0; z -= p) { sb.Append(z.ToString("0") + " "); for (float x = x0; x <= x1; x += p) {
    char ch='.'; if (Physics.Raycast(new Vector3(x, 5f, z), Vector3.down, out var h, 10f, ~0, QueryTriggerInteraction.Ignore)) { float y=h.point.y; ch = y>0.6f?'P': y>=0.1f?'S': y>=-0.01f?'a':'g'; if (ch=='a') { var n=h.collider.name; nomes[n]=nomes.TryGetValue(n,out var c)?c+1:1; } }
    sb.Append(ch); } sb.Append("\n"); }
  foreach (var k in nomes) sb.Append(k.Key+"="+k.Value+" "); return sb.ToString(); } }
