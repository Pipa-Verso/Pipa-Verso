using System;
using System.Collections;
using System.Reflection;
using System.Text;
using UnityEngine;
using PipaVerse;
public static class Script {
  static readonly BindingFlags F=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
  public static string Run(){
    var j=UnityEngine.Object.FindFirstObjectByType<Jogo>(); if(j==null)return "JOGO_MISSING";
    var mf=typeof(Jogo).GetField("missao",F); var m=mf?.GetValue(j); if(m==null)return "MISSAO_MISSING";
    var list=m.GetType().GetField("praca_",F)?.GetValue(m) as IList;
    var playerKite=typeof(Jogo).GetField("pipa",F)?.GetValue(j) as Pipa;
    var b=new StringBuilder(); b.Append("scene=").Append(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name).Append(" play=").Append(UnityEditor.EditorApplication.isPlaying).Append(" SemGravar=").Append(PipaVerse.Demo.EstadoDemo.SemGravar).Append(" playerKite=").Append(playerKite?.state).Append("/").Append(playerKite?.lineLength.ToString("F1")).Append(" phase=").Append(m.GetType().GetField("fase",F)?.GetValue(m)).Append(" children=").Append(m.GetType().GetProperty("CriancasCriadas",F)?.GetValue(m)).Append(" mounting=").Append(m.GetType().GetProperty("MontandoMundo",F)?.GetValue(m)).Append(" loadedKites=").Append(m.GetType().GetProperty("PipasCarregadas",F)?.GetValue(m)).Append(" pracaCount=").Append(list?.Count ?? -1);
    int flying=0, validTargets=0; var targetSample=new StringBuilder();
    if(list!=null)for(int i=0;i<list.Count;i++){var e=list[i];var k=e?.GetType().GetField("kite",F)?.GetValue(e) as Pipa; if(k==null)continue; if(k.state==EstadoPipa.Voando){flying++;if(k.lineLength>=15f){validTargets++;if(validTargets<=5)targetSample.Append(" ").Append(k.lineLength.ToString("F1"));}}}
    b.Append(" flying=").Append(flying).Append(" validTargets=").Append(validTargets).Append(" targets=").Append(targetSample);
    return b.ToString();
  }
}
