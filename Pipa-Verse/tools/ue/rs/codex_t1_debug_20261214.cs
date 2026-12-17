// T1 (teste, 12/12/2026): lote de N cruzamentos do jogador com as crianÃƒÂ§as da praÃƒÂ§a (Missao.combate). ARG "N".
// ÃƒÂmpares = parado (a IA do Rival pilota a pipa do jogador atÃƒÂ© a linha e segue pilotando); pares = recolher (cruzou -> solta o
// piloto e segura EspaÃƒÂ§o). Por cruzamento: duraÃƒÂ§ÃƒÂ£o, terminou em corte?, quem perdeu, alturas, SaidasSemCorte. Se o jogador
// perdeu: linha da mÃƒÂ£o (comprimento x esperado), recolher dela (EspaÃƒÂ§o segurado) atÃƒÂ© zerar e o tempo. Depois relanÃƒÂ§a
// (pipa.Pegar + Lancar, o mesmo que pegar e soltar de novo). SaÃƒÂ­da: t1_linha_fatear/vigia/lote_codex_rodada13.txt
// O piloto de teste conduz sÃ³ atÃ© a interseÃ§Ã£o e se desliga nesse quadro em TODAS as rodadas; assim nÃ£o mantÃ©m as pipas prÃ³ximas e contamina A2.
using UnityEngine; using UnityEditor; using System.Reflection; using System.Collections;
public static class CodexT1SafeRunner20261214 { const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 static int N, i, semCorte0, cortes0, tick; static string fase; static double t0; static PipaVerse.Pipa alvo, pj; static PipaVerse.CombateLinha cb; static PipaVerse.Jogo j; static PipaVerse.Jogador jog;
 static System.Text.StringBuilder log=new System.Text.StringBuilder(); static float linhaNoCorte, fracCorte, trechoIni, tTrecho; static int semCorteTotal, cortesJog;
 const string ARQ="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t1_linha_fatear/vigia/codex_retest_20261214.txt";
 public static string Run(){ if(!Application.isPlaying||UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="ReeloCity"||!PipaVerse.Demo.EstadoDemo.SemGravarTeste) return "SAFETY_ABORT: require Play + ReeloCity + save guard"; N=10; i=0; j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); var t=typeof(PipaVerse.Jogo);
  pj=(PipaVerse.Pipa)t.GetField("pipa",F).GetValue(j); jog=(PipaVerse.Jogador)t.GetField("jogador",F).GetValue(j);
  var mi=t.GetField("missao",F).GetValue(j); if(pj.Active) return "SAFETY_ABORT: player kite already active"; PipaVerse.ModoJogo.Atual=PipaVerse.ModoJogo.Tipo.Historia; ((PipaVerse.Demo.Missao)mi).IniciarLivre(); cb=(PipaVerse.CombateLinha)mi.GetType().GetField("combate",F).GetValue(mi);
  log.Clear(); log.AppendLine($"lote de {N} cruzamentos  {System.DateTime.Now:HH:mm:ss}"); semCorteTotal=0; cortesJog=0;
  alvo=null; fase="preparar"; t0=Now; EditorApplication.update-=U; EditorApplication.update+=U; return "lote "+N; }
 static string Medir(Vector3[] v){float l=0f,m=0f;int ix=-1;for(int q=1;q<v.Length;q++){float d=Vector3.Distance(v[q-1],v[q]);l+=d;if(d>m){m=d;ix=q;}}return $"L={l:F2},M={m:F2}@{ix},p0={v[0]},p32={v[v.Length-1]}";}
 static double Now=>EditorApplication.timeSinceStartup;
 static void Lancar(){ if(pj.Active) return; if(pj.state==PipaVerse.EstadoPipa.Perdida) pj.Pegar(); if(pj.state==PipaVerse.EstadoPipa.Cortada) return;
  pj.Lancar(jog.PosicaoMao()); typeof(PipaVerse.Jogo).GetField("empinando",F).SetValue(j,true); }
 static PipaVerse.Pipa Alvo(){ var mi=typeof(PipaVerse.Jogo).GetField("missao",F).GetValue(j); var lista=(IList)mi.GetType().GetField("praca_",F).GetValue(mi); PipaVerse.Pipa m=null; float best=1e9f;
  foreach(var e in lista){ var k=(PipaVerse.Pipa)e.GetType().GetField("kite").GetValue(e); if(k==null||k.state!=PipaVerse.EstadoPipa.Voando||k.lineLength<15f) continue; float d=Vector3.Distance(k.Ancora,jog.Posicao); if(d<best){best=d;m=k;} } return m; }
 static bool Cruzado(){ var cr=(IDictionary)typeof(PipaVerse.CombateLinha).GetField("cruzados",F).GetValue(cb); foreach(var c in cr.Values){ var ct=c.GetType(); if(ct.GetField("top").GetValue(c)==pj||ct.GetField("baixo").GetValue(c)==pj){ fracCorte=(float)ct.GetField(ct.GetField("top").GetValue(c)==pj?"fTop":"fBaixo").GetValue(c); return true; } } return false; }
 static void Fim(string m){ log.AppendLine(m); EditorApplication.update-=U; PipaVerse.Jogo.PilotoTeste=false; PipaVerse.Jogo.AlvoPilotoTeste=null; PipaVerse.Jogo.RecolherSegurandoTeste=null; System.IO.File.WriteAllText(ARQ,log.ToString()); }
 static void U(){ try{ UCore(); } catch(System.Exception ex){ EditorApplication.update-=U; PipaVerse.Jogo.PilotoTeste=false; PipaVerse.Jogo.AlvoPilotoTeste=null; PipaVerse.Jogo.RecolherSegurandoTeste=null; System.IO.File.WriteAllText(ARQ,"RUNNER_EXCEPTION: "+ex); } } static void UCore(){ if(!Application.isPlaying||UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="ReeloCity"||!PipaVerse.Demo.EstadoDemo.SemGravarTeste){ Fim("SAFETY_ABORT: scene/play/save guard changed"); return; } if(!Application.isPlaying){ Fim("saiu do Play"); return; } double t=Now-t0; bool recolher=(i%2)==1;
  if((tick++%300)==0) System.IO.File.WriteAllText(ARQ,$"PROGRESS fase={fase} t={t:F1} state={pj.state} line={pj.lineLength:F1} active={pj.Active} pilot={PipaVerse.Jogo.PilotoTeste} target={(alvo!=null?alvo.owner:"-")} scene={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name} safe={PipaVerse.Demo.EstadoDemo.SemGravarTeste}"); switch(fase){ case "preparar": if(t>180){ Fim("NO_PLAZA_NPC"); return; } if(alvo==null||alvo.state!=PipaVerse.EstadoPipa.Voando){ alvo=Alvo(); if(alvo==null) return; } { var a=alvo.Ancora; var dir=alvo.position-a; dir.y=0f; float L=dir.magnitude; if(L<1f) return; dir.Normalize(); var inicio=a+dir*(L*0.5f); inicio.y+=50f; if(!Physics.Raycast(inicio,Vector3.down,out var h,120f)) return; jog.Teleportar(h.point+Vector3.up*0.1f); Lancar(); fase="subir"; t0=Now; return; }
   case "subir": if(!pj.Active){ Lancar(); if(t>20) { Fim("nÃƒÂ£o relanÃƒÂ§ou: "+pj.state); } return; }
    // MantÃ©m o cenÃ¡rio de aceite em 20â€“30 m de linha: recolhe atÃ© 25 m antes de comeÃ§ar o cruzamento.
    if(pj.lineLength>25.5f){ PipaVerse.Jogo.RecolherSegurandoTeste=true; return; }
    PipaVerse.Jogo.RecolherSegurandoTeste=null;
    if(t<6) return; if(alvo==null||alvo.state!=PipaVerse.EstadoPipa.Voando){ alvo=Alvo(); if(alvo==null){ if(t>90) Fim("NO_TARGET"); return; } }if(t<6) return;
    PipaVerse.Jogo.AlvoPilotoTeste=alvo; PipaVerse.Jogo.PilotoTeste=true; semCorte0=cb.SaidasSemCorte; cortes0=cb.Cortes; fase="ir"; t0=Now; return;
   case "ir": if(Cruzado()){ var pts=new Vector3[33]; int np=pj.PontosLinha(pts); float arc=0f,maxSeg=0f; for(int z=1;z<np;z++){float ds=Vector3.Distance(pts[z-1],pts[z]);arc+=ds;maxSeg=Mathf.Max(maxSeg,ds);} var core=(Vector3[])typeof(PipaVerse.Pipa).GetField("linePts",F).GetValue(pj); var body=(Vector3[])typeof(PipaVerse.Pipa).GetField("linhaComFolgaCorpo",F).GetValue(pj); var smooth=(Vector3[])typeof(PipaVerse.Pipa).GetField("linhaSuave",F).GetValue(pj); bool bodyOn=(bool)typeof(PipaVerse.Pipa).GetField("linhaComFolgaAtiva",F).GetValue(pj); bool smoothOn=(bool)typeof(PipaVerse.Pipa).GetField("suaveAtiva",F).GetValue(pj); log.AppendLine($"# GEOMETRIA f={fracCorte:F3} lineLength={pj.lineLength:F2} visual={Medir(pts)} core={Medir(core)} body={Medir(body)} smooth={Medir(smooth)} bodyOn={bodyOn} smoothOn={smoothOn} anchor={pj.Ancora} position={pj.position} feet={jog.Posicao} hand={jog.PosicaoMao()}"); log.AppendLine("# VIS="+string.Join(";",System.Array.ConvertAll(pts,v=>v.ToString("F2")))); fase="cruz"; t0=Now; linhaNoCorte=pj.lineLength;
    // A2: ao registrar o cruzamento, solta o piloto de teste em TODAS as rodadas.
    // Se a IA continuar mirando a pipa-alvo durante um teste "parado", ela aproxima
    // artificialmente as pipas e invalida a mediÃ§Ã£o de proximidade/arrasto.
    PipaVerse.Jogo.PilotoTeste=false; PipaVerse.Jogo.AlvoPilotoTeste=null;
    if(recolher) PipaVerse.Jogo.RecolherSegurandoTeste=true;
    return; }
    if(!pj.Active){ log.AppendLine($"#{i+1} pipa saiu do ar antes de cruzar ({pj.state})"); fase="pos"; t0=Now; return; }
    if(alvo.state!=PipaVerse.EstadoPipa.Voando||t>60){ fase="subir"; alvo=null; t0=Now-6; PipaVerse.Jogo.PilotoTeste=false; } return;
   case "cruz": if(Cruzado()){ linhaNoCorte=pj.Active?pj.lineLength:linhaNoCorte; if(t>30){ Fim($"#{i+1} cruzado hÃƒÂ¡ 30 s: travou"); } return; }
    { int sc=cb.SaidasSemCorte-semCorte0; semCorteTotal+=sc; bool perdeu=pj.state==PipaVerse.EstadoPipa.Cortada; bool ganhou=alvo.state==PipaVerse.EstadoPipa.Cortada; if(perdeu) cortesJog++;
      log.AppendLine($"#{i+1} {(recolher?"recolher":"parado  ")} cruzado {t:F1} s | corte={(perdeu||ganhou?"SIM":"NÃƒÆ’O")} perdeu={(perdeu?"jogador":ganhou?alvo.owner:"ninguÃƒÂ©m")} | alt jogador {pj.position.y-pj.Ancora.y:F1} m, crianÃƒÂ§a {alvo.position.y-alvo.Ancora.y:F1} m | saÃƒÂ­das sem corte +{sc} | jogador {pj.state} crianÃƒÂ§a {alvo.state}");
      PipaVerse.Jogo.PilotoTeste=false; PipaVerse.Jogo.RecolherSegurandoTeste=null; i++;
      if(perdeu){ var tm=pj.TrechoMao; trechoIni=tm!=null?tm.Comprimento:0f; log.AppendLine($"   linha da mÃƒÂ£o: {(tm!=null?$"{(tm.ComprimentoAlvo>0f?tm.ComprimentoAlvo:tm.Comprimento):F1} m (na tela ao cortar {tm.Comprimento:F1} m)":"NENHUMA")} (esperado fÃƒâ€”L = {fracCorte:F2}Ãƒâ€”{linhaNoCorte:F1} = {fracCorte*linhaNoCorte:F1} m)"); log.AppendLine($"   f_real={((pj.TrechoMao!=null?pj.TrechoMao.ComprimentoAlvo:0f)/Mathf.Max(0.01f,pj.lineLength)):F3}"); fase="trecho"; }
      else fase="pos"; t0=Now; } return;
   case "trecho": { var tm=pj.TrechoMao; if(t<3) return; if(PipaVerse.Jogo.RecolherSegurandoTeste!=true){ PipaVerse.Jogo.RecolherSegurandoTeste=true; tTrecho=(float)t; trechoIni=tm!=null?tm.Comprimento:0f; }
     if(tm==null||tm.Acabou){ float dur=(float)t-tTrecho; log.AppendLine($"   recolheu {trechoIni:F1} m em {dur:F1} s ({(dur>0?trechoIni/dur:0):F1} m/s; velRecolher {pj.VelRecolher:F1})"); PipaVerse.Jogo.RecolherSegurandoTeste=null; fase="pos"; t0=Now; }
     else if(t>40){ log.AppendLine($"   recolher nÃƒÂ£o acabou: {tm.Comprimento:F1} m"); PipaVerse.Jogo.RecolherSegurandoTeste=null; fase="pos"; t0=Now; } } return;
   case "pos": if(i>=N){ Fim($"FIM: {i} cruzamentos, saÃƒÂ­das sem corte = {semCorteTotal}, jogador cortado {cortesJog}x"); return; }
    if(pj.state==PipaVerse.EstadoPipa.Cortada&&t<40) return; alvo=null; fase="preparar"; t0=Now; System.IO.File.WriteAllText(ARQ,log.ToString()); return; } } }











