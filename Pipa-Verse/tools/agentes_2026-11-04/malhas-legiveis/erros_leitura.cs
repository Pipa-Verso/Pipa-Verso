// agente G: conta no Editor.log as mensagens de malha não legível desde a marca gravada por marcar.cs
using UnityEngine;
public static class Script {
  public static string Run() {
    var log = System.Environment.GetEnvironmentVariable("LOCALAPPDATA") + "/Unity/Editor/Editor.log";
    string t; using (var fs = new System.IO.FileStream(log, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.ReadWrite)) using (var r = new System.IO.StreamReader(fs)) t = r.ReadToEnd();
    int i = t.LastIndexOf("[G-MARCA]"); if (i >= 0) t = t.Substring(i);
    var sb = new System.Text.StringBuilder(); int n = 0;
    foreach (var l in t.Split('\n'))
      if (l.Contains("not readable") || l.Contains("isReadable") || l.Contains("Not allowed to access") || l.Contains("sem Read/Write") || l.Contains("sem leitura") || l.Contains("grama sem cpu")) { n++; if (n <= 30) sb.AppendLine(l.Trim()); }
    return "linhas de malha não legível: " + n + "\n" + sb;
  }
}
