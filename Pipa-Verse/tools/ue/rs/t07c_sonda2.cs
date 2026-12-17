using UnityEngine; using UnityEditor; using System.Text;
public static class Script {
  static string Cam(Transform t){ string s=t.name; for(var p=t.parent;p;p=p.parent) s=p.name+"/"+s; return s; }
  public static string Run() { var sb = new StringBuilder();
    void L(string nome, Vector2 a, Vector2 b, float st) { sb.AppendLine("== " + nome); string ult = null; float ini = 0; float len = Vector2.Distance(a, b);
      for (float s = 0; s <= len + 0.01f; s += st) { var q = Vector2.Lerp(a, b, s / len); string k = "nada";
        if (Physics.Raycast(new Vector3(q.x, 150, q.y), Vector3.down, out var h, 300, ~0, QueryTriggerInteraction.Ignore)) { var c = Cam(h.collider.transform); var p = c.Split('/'); k = (p.Length > 3 ? p[1] + "/" + p[2] + "/" + p[3] : c) + " y=" + h.point.y.ToString("F2"); k = System.Text.RegularExpressions.Regex.Replace(k, @"_\d{3,}", "_#"); }
        k = System.Text.RegularExpressions.Regex.Replace(k, @" y=[\d,.-]+$", m => k.Contains("CasasNovas") ? "" : m.Value); if (k != ult) { if (ult != null) sb.AppendLine($"  {ini:F1}..{s - st:F1}: {ult}"); ult = k; ini = s; } }
      sb.AppendLine($"  {ini:F1}..{len:F1}: {ult}"); }
    L("x=963 z -125->-40", new Vector2(963, -125), new Vector2(963, -40), 0.5f);
    L("x=945 z -125->-40", new Vector2(945, -125), new Vector2(945, -40), 0.5f);
    L("z=-110 x 920->995", new Vector2(920, -110), new Vector2(995, -110), 0.5f);
    L("z=-80 x 920->995", new Vector2(920, -80), new Vector2(995, -80), 0.5f);
    L("z=-65 x 920->995", new Vector2(920, -65), new Vector2(995, -65), 0.5f);
    L("x=973 z 60->125", new Vector2(973, 60), new Vector2(973, 125), 0.5f);
    return sb.ToString(); } }
