// T1 (teste sintético): mede o recolher da linha da mão em TEMPO SIMULADO. Pipa própria (vento sem rajada), voa 600 passos de 1/60 s,
// é cortada na fração 0,6, a linha da mão cai 60 passos e então o Espaço segurado (RecolhendoTrecho) enrola contando os passos.
// Resultado: metros enrolados ÷ (passos/60) e o comprimento a cada 0,5 s simulado (para ver se desacelera no fim).
using UnityEngine;
public static class Script { public static string Run(){
  const float H=1f/60f; var v=new PipaVerse.Vento{ rajadas=0f }; var p=new PipaVerse.Pipa(v, Color.white){ linhaNaMaoAoCortar=true };
  var mao=new Vector3(0f,300f,0f); var c=new PipaVerse.ControlesPipa(); p.Lancar(mao);
  for(int i=0;i<600;i++){ c.release=i<400; p.Update(H,mao,c); }
  float L=p.lineLength; p.Cortar(0.6f); var tm=p.TrechoMao; if(tm==null) return "sem linha da mão (L="+L+")";
  float esperado=0.6f*L, c0=tm.Comprimento; c.release=false;
  for(int i=0;i<60;i++) p.Update(H,mao,c);
  float ini=p.TrechoMao.Comprimento; p.RecolhendoTrecho=true; int passos=0; string serie="";
  while(p.TrechoMao!=null&&passos<6000){ if(passos%30==0) serie+=$"{passos*H:F1}s:{p.TrechoMao.Comprimento:F1} "; p.Update(H,mao,c); passos++; }
  float tSim=passos*H; string r=$"L={L:F1} m; linha da mão no corte {c0:F2} m (esperado 0,6×L = {esperado:F2}); antes do recolher {ini:F2} m; enrolou em {passos} passos = {tSim:F2} s simulados -> {(ini-0.3f)/tSim:F2} m/s (até 0,3 m, quando some) | VelRecolher={p.VelRecolher:F1} | série: {serie}";
  p.Sumir(); System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t1_linha_fatear/depois/recolher_sim.txt", r); return r; } }
