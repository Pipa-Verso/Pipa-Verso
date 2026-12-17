using UnityEngine; using UnityEditor; using System.Text;
public static class Script {
  static string Cam(Transform t){ string s=t.name; for(var p=t.parent;p;p=p.parent) s=p.name+"/"+s; return s; }
  public static string Run() { var sb = new StringBuilder();
    void L(string nome, Vector2 a, Vector2 b, float st) { sb.AppendLine("== " + nome); string ult = null; float ini = 0; float len = Vector2.Distance(a, b);
      for (float s = 0; s <= len + 0.01f; s += st) { var q = Vector2.Lerp(a, b, s / len); string k = "nada";
        if (Physics.Raycast(new Vector3(q.x, 150, q.y), Vector3.down, out var h, 300, ~0, QueryTriggerInteraction.Ignore)) { var c = Cam(h.collider.transform); var p = c.Split('/'); k = (p.Length > 3 ? p[1] + "/" + p[2] + "/" + p[3] : c) + " y=" + h.point.y.ToString("F2"); k = System.Text.RegularExpressions.Regex.Replace(k, @"_\d{3,}", "_#"); }
        k = System.Text.RegularExpressions.Regex.Replace(k, @" y=[\d,.-]+$", m => k.Contains("CasasNovas") ? "" : m.Value); if (k != ult) { if (ult != null) sb.AppendLine($"  {ini:F1}..{s - st:F1}: {ult}"); ult = k; ini = s; } }
      sb.AppendLine($"  {ini:F1}..{len:F1}: {ult}"); }
    L("z=-86 x 915->932", new Vector2(915, -86), new Vector2(932, -86), 0.25f);
    L("z=-76 x 915->932", new Vector2(915, -76), new Vector2(932, -76), 0.25f);
    L("x=926 z -95->-50", new Vector2(926, -95), new Vector2(926, -50), 0.5f);
    return sb.ToString(); } }
