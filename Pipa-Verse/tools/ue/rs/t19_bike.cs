// 12/11 (t19 bike na parede). Só em Play. ARG:
//  "montar x;y;z;dirGraus" — tira da bike, põe o jogador em (x,y,z), traz a BMX livre mais perto para lá apontando dirGraus
//                            (0 = +Z, 90 = +X) e monta (E).
//  "vigia S nome"         — grava por S s, a cada quadro: t, pos, v interna do Pedalar, velocidade medida, yaw, ativo, impacto
//  "estado"               — ativo/v/pos
using UnityEngine; using UnityEditor; using System.Reflection; using System.Linq;
public static class Script {
 const string ARG="@ARG@"; const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 static double fim,t0; static Vector3 ant; static System.Text.StringBuilder log=new System.Text.StringBuilder(); static string arq;
 const string PASTA="D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t19_bike_parede/";
 static PipaVerse.Pedalar Pd(){ var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog=(PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador",F).GetValue(j); return jog.GetComponent<PipaVerse.Pedalar>(); }
 static float V(PipaVerse.Pedalar pd)=>(float)typeof(PipaVerse.Pedalar).GetField("v",F).GetValue(pd);
 static float Yaw(PipaVerse.Pedalar pd)=>(float)typeof(PipaVerse.Pedalar).GetField("yaw",F).GetValue(pd)*Mathf.Rad2Deg;
 public static string Run(){
  if(!Application.isPlaying) return "fora do Play";
  var pd=Pd(); var jog=pd.GetComponent<PipaVerse.Jogador>(); var ci=System.Globalization.CultureInfo.InvariantCulture;
  if(ARG.StartsWith("montar ")){
   var a=ARG.Substring(7).Split(';'); var p=new Vector3(float.Parse(a[0],ci),float.Parse(a[1],ci),float.Parse(a[2],ci)); float g=float.Parse(a[3],ci)*Mathf.Deg2Rad;
   if(pd.Ativo) pd.Desmontar();
   jog.Teleportar(p);
   var b=PipaVerse.Bicicleta.Todos.Where(x=>x!=null&&!x.Montada).OrderBy(x=>(x.transform.position-p).sqrMagnitude).FirstOrDefault(); if(b==null) return "sem bike";
   var dir=new Vector3(Mathf.Sin(g),0,Mathf.Cos(g));
   b.transform.SetPositionAndRotation(p, Quaternion.LookRotation(dir)); Physics.SyncTransforms();
   bool ok=pd.AlternarMontar(true);
   return $"montar={ok} bike={b.name} em {p} dir={dir}";
  }
  if(ARG.StartsWith("vigia ")){
   var a=ARG.Split(' '); arq=PASTA+"vigia_"+a[2]+".txt"; log.Clear(); t0=EditorApplication.timeSinceStartup; fim=t0+float.Parse(a[1],ci); ant=jog.transform.position;
   log.AppendLine("t(s)\tdt\tx\tz\tv_interna\tvel_medida\tyaw\tativo\timpacto\tabsorveu");
   EditorApplication.update-=Q; EditorApplication.update+=Q; return "vigiando "+arq;
  }
  return $"ativo={pd.Ativo} anim={pd.Animando} v={V(pd):F2} yaw={Yaw(pd):F1} pos={jog.transform.position}";
 }
 static float tAnt;
 static void Q(){
  if(!Application.isPlaying||EditorApplication.timeSinceStartup>=fim){ EditorApplication.update-=Q; System.IO.File.WriteAllText(arq,log.ToString()); return; }
  var pd=Pd(); var p=pd.transform.position; float t=Time.time; float dt=t-tAnt; if(dt<=1e-5f) return; tAnt=t;
  var d=p-ant; d.y=0; ant=p;
  log.AppendLine($"{EditorApplication.timeSinceStartup-t0:F3}\t{dt:F3}\t{p.x:F2}\t{p.z:F2}\t{V(pd):F2}\t{d.magnitude/dt:F2}\t{Yaw(pd):F1}\t{pd.Ativo}\t{Time.time-pd.UltimoImpactoReal<0.3f}\t{pd.AbsorveuBatida}");
 }
}
