using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Linq;
// T09 (29/10): custo LIMPO da grama no Play, tudo neste script: desliga, espera 5 s, mede 120 quadros; liga, espera 5 s, mede 120; 2 vezes. Grava em ms_custo.txt
public static class Script {
  const string LOG="D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/APROVACAO_29-10/T09/play/ms_custo.txt";
  static GameObject g; static int fase; static double t0; static int ult; static List<float> amostra=new List<float>(); static string rot="@ARG@";
  public static string Run() { if(!Application.isPlaying) return "fora do Play";
    foreach(var v in Resources.FindObjectsOfTypeAll<PipaVerse.VegetacaoChao>()) if(v.name=="GramaCurta_Campao" && v.gameObject.scene.IsValid()) g=v.gameObject;
    if(!g) return "sem grama"; fase=0; t0=EditorApplication.timeSinceStartup; amostra.Clear(); g.SetActive(false); EditorApplication.update-=U; EditorApplication.update+=U; return "custo começou"; }
  static void U(){ if(!Application.isPlaying){EditorApplication.update-=U;return;}
    bool com=(fase%2)==1; double dt=EditorApplication.timeSinceStartup-t0;
    if(dt<5) return; if(Time.frameCount==ult) return; ult=Time.frameCount; amostra.Add(Time.unscaledDeltaTime*1000f);
    if(amostra.Count>=120){ var c=amostra.OrderBy(x=>x).ToList(); System.IO.File.AppendAllText(LOG,$"{System.DateTime.Now:HH:mm:ss} {rot} {(com?"COM":"SEM")} grama: mediana {c[c.Count/2]:F2} ms, média {c.Average():F2} ms, p90 {c[(int)(c.Count*0.9f)]:F2} ms (120 quadros; ativa={g.activeInHierarchy})\n");
      amostra.Clear(); fase++; t0=EditorApplication.timeSinceStartup; if(fase>=4){ g.SetActive(true); EditorApplication.update-=U; return; } g.SetActive((fase%2)==1); } } }
