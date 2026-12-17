using UnityEngine; using UnityEditor;
public static class Script { const string ARG="@ARG@"; static double fim; static string modo;
 public static string Run(){ var p=ARG.Split(' '); modo=p[1]; fim=EditorApplication.timeSinceStartup+float.Parse(p[0],System.Globalization.CultureInfo.InvariantCulture); EditorApplication.update-=Q; EditorApplication.update+=Q; Q(); return "linha "+ARG; }
 static void Q(){ bool fimJa=!Application.isPlaying||EditorApplication.timeSinceStartup>=fim; if(fimJa){ EditorApplication.update-=Q; PipaVerse.Jogo.SoltarTeste=null; PipaVerse.Jogo.PuxarTeste=null; return; }
  if(modo=="dar") PipaVerse.Jogo.SoltarTeste=true; else PipaVerse.Jogo.PuxarTeste=true; } }
