// T1 (teste, 12/12/2026): lote de N cruzamentos do jogador com as crianÃ§as da praÃ§a (Missao.combate). ARG "N".
// Ãmpares = parado (a IA do Rival pilota a pipa do jogador atÃ© a linha e segue pilotando); pares = recolher (cruzou -> solta o
// piloto e segura EspaÃ§o). Por cruzamento: duraÃ§Ã£o, terminou em corte?, quem perdeu, alturas, SaidasSemCorte. Se o jogador
// perdeu: linha da mÃ£o (comprimento x esperado), recolher dela (EspaÃ§o segurado) atÃ© zerar e o tempo. Depois relanÃ§a
// (pipa.Pegar + Lancar, o mesmo que pegar e soltar de novo). SaÃ­da: t1_linha_fatear/vigia/lote_codex_rodada13.txt
// O piloto de teste conduz só até a interseção e se desliga nesse quadro em TODAS as rodadas; assim não mantém as pipas próximas e contamina A2.
using UnityEngine; using UnityEditor; using System.Reflection; using System.Collections;
public static class Script { const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 static int N, i, semCorte0, cortes0; static string fase; static double t0; static PipaVerse.Pipa alvo, pj; static PipaVerse.CombateLinha cb; static PipaVerse.Jogo j; static PipaVerse.Jogador jog;
 static System.Text.StringBuilder log=new System.Text.StringBuilder(); static float linhaNoCorte, fracCorte, trechoIni, tTrecho; static int semCorteTotal, cortesJog;
 const string ARQ="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t1_linha_fatear/vigia/lote_codex_rodada28.txt";
 public static string Run(){ N=int.Parse("10"); i=0; j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); var t=typeof(PipaVerse.Jogo);
  pj=(PipaVerse.Pipa)t.GetField("pipa",F).GetValue(j); jog=(PipaVerse.Jogador)t.GetField("jogador",F).GetValue(j);
  var mi=t.GetField("missao",F).GetValue(j); cb=(PipaVerse.CombateLinha)mi.GetType().GetField("combate",F).GetValue(mi);
  log.Clear(); log.AppendLine($"lote de {N} cruzamentos  {System.DateTime.Now:HH:mm:ss}"); semCorteTotal=0; cortesJog=0;
  alvo=null; Lancar(); fase="subir"; t0=Now; EditorApplication.update-=U; EditorApplication.update+=U; return "lote "+N; }
 static double Now=>EditorApplication.timeSinceStartup;
 static void Lancar(){ if(pj.Active) return; if(pj.state==PipaVerse.EstadoPipa.Perdida) pj.Pegar(); if(pj.state==PipaVerse.EstadoPipa.Cortada) return;
  pj.Lancar(jog.PosicaoMao()); typeof(PipaVerse.Jogo).GetField("empinando",F).SetValue(j,true); }
 static PipaVerse.Pipa Alvo(){ var mi=typeof(PipaVerse.Jogo).GetField("missao",F).GetValue(j); var lista=(IList)mi.GetType().GetField("praca_",F).GetValue(mi); PipaVerse.Pipa m=null; float best=1e9f;
  foreach(var e in lista){ var k=(PipaVerse.Pipa)e.GetType().GetField("kite").GetValue(e); if(k==null||k.state!=PipaVerse.EstadoPipa.Voando||k.lineLength<15f) continue; float d=Vector3.Distance(k.Ancora,jog.Posicao); if(d<best){best=d;m=k;} } return m; }
 static bool Cruzado(){ var cr=(IDictionary)typeof(PipaVerse.CombateLinha).GetField("cruzados",F).GetValue(cb); foreach(var c in cr.Values){ var ct=c.GetType(); if(ct.GetField("top").GetValue(c)==pj||ct.GetField("baixo").GetValue(c)==pj){ fracCorte=(float)ct.GetField(ct.GetField("top").GetValue(c)==pj?"fTop":"fBaixo").GetValue(c); return true; } } return false; }
 static void Fim(string m){ log.AppendLine(m); EditorApplication.update-=U; PipaVerse.Jogo.PilotoTeste=false; PipaVerse.Jogo.AlvoPilotoTeste=null; PipaVerse.Jogo.RecolherSegurandoTeste=null; System.IO.File.WriteAllText(ARQ,log.ToString()); }
 static void U(){ if(!Application.isPlaying){ Fim("saiu do Play"); return; } double t=Now-t0; bool recolher=(i%2)==1;
  switch(fase){
   case "subir": if(!pj.Active){ Lancar(); if(t>20) { Fim("nÃ£o relanÃ§ou: "+pj.state); } return; }
    // Mantém o cenário de aceite em 20–30 m de linha: recolhe até 25 m antes de começar o cruzamento.
    if(pj.lineLength>25.5f){ PipaVerse.Jogo.RecolherSegurandoTeste=true; return; }
    PipaVerse.Jogo.RecolherSegurandoTeste=null;
    if(t<6) return; if(alvo==null||alvo.state!=PipaVerse.EstadoPipa.Voando){ alvo=Alvo(); if(alvo==null){ if(t>90) Fim("sem crianÃ§a voando"); return; }
      // embaixo da linha da crianÃ§a, na metade (como o a9_cruzar), e espera a pipa subir de novo
      var a=alvo.Ancora; var dir=alvo.position-a; dir.y=0; float L=dir.magnitude; dir.Normalize(); var p=a+dir*(L*0.5f); p.y+=50f;
      if(Physics.Raycast(p,Vector3.down,out var h,120f)) p=h.point+Vector3.up*0.1f; jog.Teleportar(p); t0=Now; return; }
    if(t<6) return;
    PipaVerse.Jogo.AlvoPilotoTeste=alvo; PipaVerse.Jogo.PilotoTeste=true; semCorte0=cb.SaidasSemCorte; cortes0=cb.Cortes; fase="ir"; t0=Now; return;
   case "ir": if(Cruzado()){ fase="cruz"; t0=Now; linhaNoCorte=pj.lineLength;
    // A2: ao registrar o cruzamento, solta o piloto de teste em TODAS as rodadas.
    // Se a IA continuar mirando a pipa-alvo durante um teste "parado", ela aproxima
    // artificialmente as pipas e invalida a medição de proximidade/arrasto.
    PipaVerse.Jogo.PilotoTeste=false; PipaVerse.Jogo.AlvoPilotoTeste=null;
    if(recolher) PipaVerse.Jogo.RecolherSegurandoTeste=true;
    return; }
    if(!pj.Active){ log.AppendLine($"#{i+1} pipa saiu do ar antes de cruzar ({pj.state})"); fase="pos"; t0=Now; return; }
    if(alvo.state!=PipaVerse.EstadoPipa.Voando||t>60){ fase="subir"; alvo=null; t0=Now-6; PipaVerse.Jogo.PilotoTeste=false; } return;
   case "cruz": if(Cruzado()){ linhaNoCorte=pj.Active?pj.lineLength:linhaNoCorte; if(t>30){ Fim($"#{i+1} cruzado hÃ¡ 30 s: travou"); } return; }
    { int sc=cb.SaidasSemCorte-semCorte0; semCorteTotal+=sc; bool perdeu=pj.state==PipaVerse.EstadoPipa.Cortada; bool ganhou=alvo.state==PipaVerse.EstadoPipa.Cortada; if(perdeu) cortesJog++;
      log.AppendLine($"#{i+1} {(recolher?"recolher":"parado  ")} cruzado {t:F1} s | corte={(perdeu||ganhou?"SIM":"NÃƒO")} perdeu={(perdeu?"jogador":ganhou?alvo.owner:"ninguÃ©m")} | alt jogador {pj.position.y-pj.Ancora.y:F1} m, crianÃ§a {alvo.position.y-alvo.Ancora.y:F1} m | saÃ­das sem corte +{sc} | jogador {pj.state} crianÃ§a {alvo.state}");
      PipaVerse.Jogo.PilotoTeste=false; PipaVerse.Jogo.RecolherSegurandoTeste=null; i++;
      if(perdeu){ var tm=pj.TrechoMao; trechoIni=tm!=null?tm.Comprimento:0f; log.AppendLine($"   linha da mÃ£o: {(tm!=null?$"{(tm.ComprimentoAlvo>0f?tm.ComprimentoAlvo:tm.Comprimento):F1} m (na tela ao cortar {tm.Comprimento:F1} m)":"NENHUMA")} (esperado fÃ—L = {fracCorte:F2}Ã—{linhaNoCorte:F1} = {fracCorte*linhaNoCorte:F1} m)"); fase="trecho"; }
      else fase="pos"; t0=Now; } return;
   case "trecho": { var tm=pj.TrechoMao; if(t<3) return; if(PipaVerse.Jogo.RecolherSegurandoTeste!=true){ PipaVerse.Jogo.RecolherSegurandoTeste=true; tTrecho=(float)t; trechoIni=tm!=null?tm.Comprimento:0f; }
     if(tm==null||tm.Acabou){ float dur=(float)t-tTrecho; log.AppendLine($"   recolheu {trechoIni:F1} m em {dur:F1} s ({(dur>0?trechoIni/dur:0):F1} m/s; velRecolher {pj.VelRecolher:F1})"); PipaVerse.Jogo.RecolherSegurandoTeste=null; fase="pos"; t0=Now; }
     else if(t>40){ log.AppendLine($"   recolher nÃ£o acabou: {tm.Comprimento:F1} m"); PipaVerse.Jogo.RecolherSegurandoTeste=null; fase="pos"; t0=Now; } } return;
   case "pos": if(i>=N){ Fim($"FIM: {i} cruzamentos, saÃ­das sem corte = {semCorteTotal}, jogador cortado {cortesJog}x"); return; }
    if(pj.state==PipaVerse.EstadoPipa.Cortada&&t<40) return; alvo=null; Lancar(); fase="subir"; t0=Now; System.IO.File.WriteAllText(ARQ,log.ToString()); return; } } }








