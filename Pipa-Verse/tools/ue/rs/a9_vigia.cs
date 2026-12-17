// 12/11 (a9): grava (a cada quadro, por @ARG@ s) as mudanças de estado da pipa do jogador, do cruzamento, dos toques do som e dos avisos do HUD
using UnityEngine; using UnityEditor; using System.Reflection;
public static class Script { const string ARG="@ARG@"; const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public; static double fim, t0; static string ult=""; static int fotos; static System.Text.StringBuilder log=new System.Text.StringBuilder();
 public static string Run(){ if(ARG=="ler") return System.IO.File.Exists(Arq)?System.IO.File.ReadAllText(Arq):"sem log"; log.Clear(); ult=""; fotos=0; t0=EditorApplication.timeSinceStartup; fim=t0+float.Parse(ARG,System.Globalization.CultureInfo.InvariantCulture); EditorApplication.update-=Q; EditorApplication.update+=Q; return "vigiando"; }
 const string Arq="D:/Pipa Verse/Pipa-Verse/tools/tarefas_11-11/t4_corte_linha/teste/vigia_play.txt";
 static void Q(){ if(!Application.isPlaying||EditorApplication.timeSinceStartup>=fim){ EditorApplication.update-=Q; System.IO.File.WriteAllText(Arq,log.ToString()); return; }
  var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); if(j==null) return; var t=typeof(PipaVerse.Jogo); var pj=(PipaVerse.Pipa)t.GetField("pipa",F).GetValue(j);
  var mi=t.GetField("missao",F).GetValue(j); var cb=mi.GetType().GetField("combate",F).GetValue(mi); bool cruz=(bool)cb.GetType().GetMethod("Cruzada").Invoke(cb,new object[]{pj});
  var hud=t.GetField("hud",F).GetValue(j); var tt=(UnityEngine.UI.Text)hud.GetType().GetField("toastText",F).GetValue(hud); bool tv=tt!=null&&tt.gameObject.activeInHierarchy;
  string s=$"pipa={pj.state} cruzada={cruz} engate={(pj.EngateEm!=null?pj.EngateEm.owner:"-")} toques={PipaVerse.Audio.SomLinhaCortando.Toques} aviso={(tv?tt.text:"")}";
  if(s!=ult && fotos<3 && (s.Contains("Cortada")||(tv&&tt.text.Contains("cortou")&&!ult.Contains(tt.text)))){ fotos++; ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/missao/fotos/a9b_corte_auto"+fotos+".png"); log.AppendLine("  [foto a9b_corte_auto"+fotos+"]"); }
  if(s!=ult){ log.AppendLine($"{EditorApplication.timeSinceStartup-t0:F2}s {s}"); ult=s; System.IO.File.WriteAllText(Arq,log.ToString()); } } }
