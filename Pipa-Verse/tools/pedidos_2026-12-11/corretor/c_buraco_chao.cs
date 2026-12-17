// ARG "x0;x1;z0;z1;passo": células onde a 1ª superfície é o chão de baixo (Chao_grama_cidade, y<0) = buraco exposto; devolve contagem, caixa e a grade
using UnityEngine; using System.Text; using System.Globalization;
public static class Script { public static string Run() { var ci = CultureInfo.InvariantCulture; var a = "@ARG@".Split(';'); float x0=float.Parse(a[0],ci),x1=float.Parse(a[1],ci),z0=float.Parse(a[2],ci),z1=float.Parse(a[3],ci),p=float.Parse(a[4],ci);
  var sb = new StringBuilder(); int n = 0; var b = new Bounds(); bool f = false;
  for (float z = z1; z >= z0; z -= p) { for (float x = x0; x <= x1; x += p) { char c = '.'; if (Physics.Raycast(new Vector3(x + p/2, 30, z - p/2), Vector3.down, out var h, 60, ~0, QueryTriggerInteraction.Ignore)) { if (h.point.y < 0f) { c = '#'; n++; var q = new Vector3(x, 0, z); if (!f) { b = new Bounds(q, Vector3.zero); f = true; } else b.Encapsulate(q); } else if (h.collider.name.StartsWith("LN_R1")) c = 'r'; } sb.Append(c); } sb.Append("\n"); }
  return $"buraco {n} células, caixa {b.min:F2}->{b.max:F2}\n" + sb; } }
