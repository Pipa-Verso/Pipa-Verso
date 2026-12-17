// ARG "x0;z0;x1;z1;passo": ao longo do segmento, mostra só as trocas de superfície (nome@y)
using UnityEngine; using System.Text; using System.Globalization;
public static class Script { public static string Run() { var ci = CultureInfo.InvariantCulture; var a = "@ARG@".Split(';'); float x0=float.Parse(a[0],ci),z0=float.Parse(a[1],ci),x1=float.Parse(a[2],ci),z1=float.Parse(a[3],ci),p=float.Parse(a[4],ci);
  var sb = new StringBuilder(); string ant = ""; float L = Vector2.Distance(new Vector2(x0,z0), new Vector2(x1,z1));
  for (float s = 0; s <= L; s += p) { float t = s / L; float x = Mathf.Lerp(x0,x1,t), z = Mathf.Lerp(z0,z1,t); string k = "nada";
    if (Physics.Raycast(new Vector3(x, 30, z), Vector3.down, out var h, 60, ~0, QueryTriggerInteraction.Ignore)) k = h.collider.name + "@" + h.point.y.ToString("0.00", ci);
    if (k != ant) { sb.Append($"[{x:F2},{z:F2}] {k}; "); ant = k; } }
  return sb.ToString(); } }
