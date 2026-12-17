// ARG "x0;x1;z0;z1;passo;largMin": trechos de calçada (colisor com 'calcada' no nome, 1º acerto) mais largos que largMin em x, por linha z
using UnityEngine; using System.Linq; using System.Globalization; using System.Text;
public static class Script { public static string Run() { var ci = CultureInfo.InvariantCulture; var a = "@ARG@".Split(';').Select(s => float.Parse(s, ci)).ToArray(); var sb = new StringBuilder(); int n = 0;
  for (float z = a[2]; z <= a[3]; z += a[4]) { float ini = float.NaN; string nm = "";
    for (float x = a[0]; x <= a[1] + a[4]; x += a[4]) { bool c = false; string cn = ""; if (x <= a[1] && Physics.Raycast(new Vector3(x, 80, z), Vector3.down, out var h, 200f, ~0, QueryTriggerInteraction.Ignore)) { cn = h.collider.name; c = cn.ToLowerInvariant().Contains("calcada") && h.point.y < 1f; }
      if (c && float.IsNaN(ini)) { ini = x; nm = cn; } else if (!c && !float.IsNaN(ini)) { if (x - ini >= a[5] && x - ini <= 40) { sb.Append($"z{z:F0} x{ini:F0}-{x:F0} {nm}; "); n++; } ini = float.NaN; } } if (n > 150) break; }
  return sb.ToString(); } }
