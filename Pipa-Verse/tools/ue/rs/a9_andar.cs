using UnityEngine; using UnityEditor; using System.Reflection;
public static class Script { const string ARG="@ARG@"; static double fim; const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run(){ var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); var t=typeof(PipaVerse.Jogo);
  t.GetField("everLocked",F)?.SetValue(j,true); Cursor.lockState=CursorLockMode.Locked;
  var jog=(PipaVerse.Jogador)t.GetField("jogador",F).GetValue(j);
  if(ARG.StartsWith("rua")){ jog.Teleportar(new Vector3(30f,0.2f,62f)); return "na rua "+jog.Posicao; }
  float s=float.Parse(ARG, System.Globalization.CultureInfo.InvariantCulture);
  PipaVerse.Jogo.DirTeste=Vector3.left; fim=EditorApplication.timeSinceStartup+s; EditorApplication.update-=Fim; EditorApplication.update+=Fim;
  return "andando "+s+" s; dica="+t.GetProperty("DicaAtual",F|BindingFlags.Static)?.GetValue(j); }
 static void Fim(){ if(Application.isPlaying && EditorApplication.timeSinceStartup<fim) return; EditorApplication.update-=Fim; PipaVerse.Jogo.DirTeste=null; } }
