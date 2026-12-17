// T1: em paralelo ao lote, mede cada recolher da linha da mão em passos simulados (contador do combate = 1 por passo fixo de 1/60 s)
using UnityEngine; using UnityEditor; using System.Reflection;
public static class Script { const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 static object cb; static PipaVerse.Pipa pj; static int p0; static float c0; static double r0; static bool em; static float cAnt; static int pAnt; static double fim;
 const string ARQ="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t1_linha_fatear/depois/recolher_play.txt";
 static int Passo()=>(int)typeof(PipaVerse.CombateLinha).GetField("passo",F).GetValue(cb);
 public static string Run(){ var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); pj=(PipaVerse.Pipa)typeof(PipaVerse.Jogo).GetField("pipa",F).GetValue(j);
  var mi=typeof(PipaVerse.Jogo).GetField("missao",F).GetValue(j); cb=mi.GetType().GetField("combate",F).GetValue(mi); em=false; fim=EditorApplication.timeSinceStartup+@ARG@;
  EditorApplication.update-=U; EditorApplication.update+=U; return "medindo"; }
 static void U(){ if(!Application.isPlaying||EditorApplication.timeSinceStartup>fim){ EditorApplication.update-=U; return; }
  var tm=pj.TrechoMao; bool rec=tm!=null&&pj.RecolhendoTrecho;
  if(rec&&!em){ em=true; p0=Passo(); c0=tm.Comprimento; r0=EditorApplication.timeSinceStartup; }
  if(em&&tm!=null){ cAnt=tm.Comprimento; pAnt=Passo(); }
  if(em&&(tm==null||!pj.RecolhendoTrecho)){ em=false; int dp=pAnt-p0; double dr=EditorApplication.timeSinceStartup-r0; float m=c0-(tm==null?0.3f:tm.Comprimento);
   System.IO.File.AppendAllText(ARQ,$"recolheu {m:F1} m em {dp} passos simulados = {dp/60f:F2} s -> {(dp>0?m/(dp/60f):0):F2} m/s simulados | tempo real {dr:F2} s -> {m/dr:F2} m/s reais | razão sim/real {dp/60f/dr:F2}\n"); } } }
