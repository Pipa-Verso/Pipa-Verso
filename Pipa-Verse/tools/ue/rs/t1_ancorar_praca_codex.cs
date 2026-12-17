// 12/11 (a9): leva o jogador para debaixo da linha da crianÃ§a empinando mais perto (para cruzar as linhas de verdade no Play)
using UnityEngine; using System.Reflection; using System.Collections;
public static class Script { const string ARG="0.6"; const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run(){ var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); var t=typeof(PipaVerse.Jogo); var jog=(PipaVerse.Jogador)t.GetField("jogador",F).GetValue(j);
  var mi=t.GetField("missao",F).GetValue(j); var lista=(IList)mi.GetType().GetField("praca_",F).GetValue(mi); var pj=(PipaVerse.Pipa)t.GetField("pipa",F).GetValue(j);
  if(ARG=="estado"){ string s=""; foreach(var e in lista){ var et=e.GetType(); var k=(PipaVerse.Pipa)et.GetField("kite").GetValue(e); if((string)et.GetField("nome").GetValue(e)!=alvoNome) continue; s=$"{alvoNome} estado={k.state} engate={(k.EngateEm!=null)} corta={k.canCutLines}"; }
    var cb=mi.GetType().GetField("combate",F).GetValue(mi); bool cruz=(bool)cb.GetType().GetMethod("Cruzada").Invoke(cb,new object[]{pj});
    return s+$" | jogador estado={pj.state} cruzada={cruz} engate={(pj.EngateEm!=null)} toques={PipaVerse.Audio.SomLinhaCortando.Toques} alt={pj.position.y:F1}"; }
  object melhor=null; float md=1e9f;
  foreach(var e in lista){ var et=e.GetType(); var k=(PipaVerse.Pipa)et.GetField("kite").GetValue(e); int g=(int)et.GetField("grupo").GetValue(e);
   if(g==0||k.state!=PipaVerse.EstadoPipa.Voando||(bool)et.GetField("parada").GetValue(e)) continue; float d=Vector3.Distance(k.position,jog.Posicao); if(d<md){md=d;melhor=e;} }
  if(melhor==null) return "nenhuma crianÃ§a empinando";
  var mt=melhor.GetType(); var kk=(PipaVerse.Pipa)mt.GetField("kite").GetValue(melhor); alvoNome=(string)mt.GetField("nome").GetValue(melhor);
  var a=(Vector3)typeof(PipaVerse.Pipa).GetField("anchor",F).GetValue(kk); var dir=kk.position-a; dir.y=0; float L=dir.magnitude; dir.Normalize();
  var p=a+dir*(L*float.Parse(ARG,System.Globalization.CultureInfo.InvariantCulture)); p.y+=50; if(Physics.Raycast(p,Vector3.down,out var h,120f)) p=h.point+Vector3.up*0.1f; jog.Teleportar(p);
  var rig=t.GetField("rig",F).GetValue(j) as PipaVerse.CameraRig; if(rig!=null){ rig.yaw=Quaternion.LookRotation(dir).eulerAngles.y; rig.pitch=20f; }
  return $"{alvoNome} grupo={mt.GetField("grupo").GetValue(melhor)} corta={kk.canCutLines} mao={a} pipa={kk.position} L={L:F1} jogador em {p}"; }
 static string alvoNome=""; }

