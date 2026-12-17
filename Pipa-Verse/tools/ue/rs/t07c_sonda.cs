using UnityEngine; using UnityEditor; using System.Text;
public static class Script {
  static string Cam(Transform t){ string s=t.name; for(var p=t.parent;p;p=p.parent) s=p.name+"/"+s; return s; }
  public static string Run() { var sb = new StringBuilder();
    void L(string nome, Vector2 a, Vector2 b, float st) { sb.AppendLine("== " + nome); string ult = null; float ini = 0; float len = Vector2.Distance(a, b);
      for (float s = 0; s <= len + 0.01f; s += st) { var q = Vector2.Lerp(a, b, s / len); string k = "nada";
        if (Physics.Raycast(new Vector3(q.x, 150, q.y), Vector3.down, out var h, 300, ~0, QueryTriggerInteraction.Ignore)) { var c = Cam(h.collider.transform); var p = c.Split('/'); k = (p.Length > 3 ? p[1] + "/" + p[2] + "/" + p[3] : c) + " y=" + h.point.y.ToString("F2"); k = System.Text.RegularExpressions.Regex.Replace(k, @"_\d{3,}", "_#"); }
        if (k != ult) { if (ult != null) sb.AppendLine($"  {ini:F1}..{s - st:F1}: {ult}"); ult = k; ini = s; } }
      sb.AppendLine($"  {ini:F1}..{len:F1}: {ult}"); }
    L("x=975 z 45->85", new Vector2(975, 45), new Vector2(975, 85), 0.5f);
    L("z=68 x 940->1000", new Vector2(940, 68), new Vector2(1000, 68), 0.5f);
    L("z=95 x 940->1000", new Vector2(940, 95), new Vector2(1000, 95), 0.5f);
    L("z=44 x 940->1000", new Vector2(940, 44), new Vector2(1000, 44), 0.5f);
    L("x=950 z -50->60", new Vector2(950, -50), new Vector2(950, 60), 0.5f);
    L("z=-100 x 620->990", new Vector2(620, -100), new Vector2(990, -100), 1f);
    return sb.ToString(); } }
