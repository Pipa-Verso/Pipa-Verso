using UnityEngine; using System.Reflection;
public static class Script { const string ARG="@ARG@"; public static string Run(){ var F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public; var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); var t=typeof(PipaVerse.Jogo);
 // fecha qualquer painel de loja aberto (Esc lógico: inventário/oficinas)
 foreach(var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)){ var tn=mb.GetType().Name; if(tn=="Bicicletaria"||tn=="LojaSkate"){ var m=mb.GetType().GetMethod("Fechar",F); if(m!=null && m.GetParameters().Length==0) m.Invoke(mb,null); } }
 var inv=t.GetField("inventario",F).GetValue(j); var fe=inv.GetType().GetMethod("Fechar",F); if(fe!=null&&fe.GetParameters().Length==0) fe.Invoke(inv,null);
 var jog=(PipaVerse.Jogador)t.GetField("jogador",F).GetValue(j); string s="";
 foreach(var v in Object.FindObjectsByType<PipaVerse.LojaVitrineRodas>(FindObjectsSortMode.None)){ if(!v.name.StartsWith(ARG)) continue;
  var mn=(Vector3)typeof(PipaVerse.LojaVitrineRodas).GetField("caixaMin",F).GetValue(v); var piso=(float)typeof(PipaVerse.LojaVitrineRodas).GetField("pisoY",F).GetValue(v);
  var loc=new Vector3(1.0f,0f,-1.6f); var p=v.transform.TransformPoint(loc); p.y=piso+0.05f; jog.Teleportar(p);
  var cam=t.GetField("rig",F).GetValue(j) as PipaVerse.CameraRig; if(cam!=null){ cam.yaw=v.transform.eulerAngles.y+180f; cam.pitch=8f; }
  return $"{v.name} tp={p} dentro={v.Dentro(p)} inv={inv.GetType().GetProperty("Aberto").GetValue(inv)} tela={t.GetField("tela",F).GetValue(j)}"; }
 return "nenhuma "+ARG; } }
