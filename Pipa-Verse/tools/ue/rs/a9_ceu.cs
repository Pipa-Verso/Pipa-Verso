using UnityEngine; using UnityEditor; using System.Reflection;
public static class Script { const string ARG="@ARG@"; static double fim; static PipaVerse.CameraRig rig; static float alvo; const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run(){ var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); var t=typeof(PipaVerse.Jogo); Cursor.lockState=CursorLockMode.Locked;
  if(ARG=="correr"){ PipaVerse.Jogo.CorrerTeste=true; PipaVerse.Jogo.DirTeste=Vector3.left; fim=EditorApplication.timeSinceStartup+3; EditorApplication.update-=Fim2; EditorApplication.update+=Fim2; return "correndo 3 s"; }
  rig=(PipaVerse.CameraRig)t.GetField("rig",F).GetValue(j); alvo=float.Parse(ARG,System.Globalization.CultureInfo.InvariantCulture);
  fim=EditorApplication.timeSinceStartup+6; EditorApplication.update-=Fim; EditorApplication.update+=Fim;
  var pipa=t.GetField("pipa",F).GetValue(j) as PipaVerse.Pipa;
  return $"olhando pitch={alvo}; ang={t.GetProperty("AnguloCameraCeu",F).GetValue(j)} pipaInWorld={(pipa!=null?pipa.InWorld.ToString():"null")} dica={t.GetProperty("DicaAtual",F|BindingFlags.Static)?.GetValue(j)}"; }
 static void Fim(){ if(rig!=null) rig.pitch=alvo; if(Application.isPlaying && EditorApplication.timeSinceStartup<fim) return; EditorApplication.update-=Fim; }
 static void Fim2(){ if(Application.isPlaying && EditorApplication.timeSinceStartup<fim) return; EditorApplication.update-=Fim2; PipaVerse.Jogo.DirTeste=null; PipaVerse.Jogo.CorrerTeste=false; } }
