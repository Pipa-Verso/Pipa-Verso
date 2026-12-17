// T1 (12/12/2026): vigia POR QUADRO do cruzamento da pipa do jogador (ACEITE T1, cenÃƒÂ¡rio A-CEN). ARG = "segundos rotulo" ou "ler rotulo".
// Grava em tools/pedidos_2026-12-12b/t1_linha_fatear/vigia/vigia_<rotulo>.txt: tempo, estado, engate, cruzada, t do cruzamento, linha,
// tensÃƒÂ£o, altura acima da mÃƒÂ£o, desgaste das duas, menor distÃƒÂ¢ncia entre as linhas, distÃƒÂ¢ncia entre as pipas, posiÃƒÂ§ÃƒÂ£o, toques do som,
// cortes, saÃƒÂ­das sem corte, status do painel e toast; e (A4) a menor distÃƒÂ¢ncia da linha do jogador ao corpo (sem o 1 m da mÃƒÂ£o).
// Quadro a quadro enquanto cruzada/em contato e 3 s depois; fora disso a cada 0,5 s. SÃƒÂ³ lÃƒÂª (nÃƒÂ£o muda nada no jogo).
using UnityEngine; using UnityEditor; using System.Reflection; using System.Collections;
public static class CodexT1VigiaSafe20261214 {
 const string ARG="1800 codex_t1_10x_20261214_b"; const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 static double fim,t0,ultLento,ultAtivo=-99; static string rot; static System.Text.StringBuilder log=new System.Text.StringBuilder(); static int nq; static PipaVerse.Pipa ultPar; static bool tinhaTrecho; static int nAnt, nAnt2; static float linhaAnt; static readonly Vector3[] LAnt=new Vector3[33], LAnt2=new Vector3[33], LPrev=new Vector3[33];
 static string Arq=>"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t1_linha_fatear/vigia/vigia_"+rot+".txt";
 public static string Run(){ if(!Application.isPlaying||UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="ReeloCity"||!PipaVerse.Demo.EstadoDemo.SemGravarTeste) return "SAFETY_ABORT"; var p=ARG.Split(' '); rot=p.Length>1?p[1]:"x"; if(p[0]=="ler") return System.IO.File.Exists(Arq)?System.IO.File.ReadAllText(Arq):"sem log";
  System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Arq)); log.Clear(); nq=0; t0=EditorApplication.timeSinceStartup; ultLento=-99; ultAtivo=-99;
  fim=t0+float.Parse(p[0],System.Globalization.CultureInfo.InvariantCulture); EditorApplication.update-=Q; EditorApplication.update+=Q;
  log.AppendLine("t | estado engate cruz tCruz | linha tensao alt | desg_j desg_o | dLinhas dPipas | pos | toques cortes semCorte | dLinhaCorpoPontos dLinhaCorpoSegmentos idx minHand | parceiro | status | toast | trecho(comp presa pontaChao) sobra"); return "vigiando "+ARG; }
 static readonly Vector3[] A=new Vector3[14], B=new Vector3[14], L33=new Vector3[33];
 static float MinD(Vector3[] a,int na,Vector3[] b,int nb){ float m=1e9f; for(int i=0;i+1<na;i++) for(int j=0;j+1<nb;j++){ PipaVerse.ObstaculosPipa.PontosMaisPerto(a[i],a[i+1],b[j],b[j+1],out var x,out var y,out _); m=Mathf.Min(m,Vector3.Distance(x,y)); } return m; }
 static void Q(){ if(!Application.isPlaying||UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="ReeloCity"||!PipaVerse.Demo.EstadoDemo.SemGravarTeste){ EditorApplication.update-=Q; System.IO.File.WriteAllText(Arq,log.ToString()+"\\nSAFETY_ABORT: scene/play/save guard changed"); return; } var agora=EditorApplication.timeSinceStartup;
  if(!Application.isPlaying||agora>=fim){ EditorApplication.update-=Q; log.AppendLine($"FIM quadros={nq}"); System.IO.File.WriteAllText(Arq,log.ToString()); return; }
  var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); if(j==null) return; var t=typeof(PipaVerse.Jogo);
  var pj=(PipaVerse.Pipa)t.GetField("pipa",F).GetValue(j); var jog=(PipaVerse.Jogador)t.GetField("jogador",F).GetValue(j);
  var mi=t.GetField("missao",F).GetValue(j); if(mi==null) return; var cb=(PipaVerse.CombateLinha)mi.GetType().GetField("combate",F).GetValue(mi);
  bool cruz=cb.Cruzada(pj), cont=cb.EmContato(pj);
  // parceiro: o do cruzamento (registro privado) ou a linha mais perto
  PipaVerse.Pipa par=null; float tc=-1f;
  var dic=(IDictionary)typeof(PipaVerse.CombateLinha).GetField("cruzados",F).GetValue(cb);
  foreach(DictionaryEntry de in dic){ var c=de.Value; var ct=c.GetType(); var top=(PipaVerse.Pipa)ct.GetField("top").GetValue(c); var bx=(PipaVerse.Pipa)ct.GetField("baixo").GetValue(c);
   if(top==pj||bx==pj){ par=top==pj?bx:top; tc=(float)ct.GetField("t").GetValue(c); } }
  if(par!=null&&tc>=0f) ultPar=par; else if(ultPar!=null){ log.AppendLine($"# cruzamento acabou: parceiro {ultPar.owner} estado={ultPar.state} jogador={pj.state}"); ultPar=null; }
  int na=pj.PontosLinha(A); float dl=-1f,dp=-1f;
  if(par==null&&na>1){ float best=1e9f; var lista=(IList)mi.GetType().GetField("praca_",F).GetValue(mi);
   foreach(var e in lista){ var k=(PipaVerse.Pipa)e.GetType().GetField("kite").GetValue(e); if(k==null||!k.Active) continue; int nb=k.PontosLinha(B); if(nb<2) continue; float d=MinD(A,na,B,nb); if(d<best){best=d;par=k;} } }
  if(par!=null&&na>1){ int nb=par.PontosLinha(B); if(nb>1) dl=MinD(A,na,B,nb); dp=Vector3.Distance(pj.position,par.position); }
  // A4: menor distÃƒÂ¢ncia da linha desenhada do jogador ao corpo (cÃƒÂ¡psula pÃƒÂ©sÃ¢â€ â€™cabeÃƒÂ§a), sem o 1 m junto da mÃƒÂ£o
  float dCorpo=-1f,dSeg=-1f,maoMin=-1f; int idxMin=-1;
  if(pj.Active&&jog!=null){ var lr=pj.Linha; int n=lr!=null?Mathf.Min(lr.positionCount,33):0; if(n>1){
   lr.GetPositions(L33); var mao=jog.PosicaoMao(); var pe=jog.Posicao; var cab=pe+Vector3.up*1.75f; float m=1e9f,ms=1e9f; idxMin=-1;
   for(int i=0;i<n;i++){ float dh=Vector3.Distance(L33[i],mao); if(dh<1f) continue;
    PipaVerse.ObstaculosPipa.PontosMaisPerto(pe,cab,L33[i],L33[i],out var x,out var y,out _); float di=Vector3.Distance(x,y);
    if(di<m){m=di;idxMin=i;maoMin=dh;}
   }
   float sHand=0f;
   for(int i=1;i<n;i++){ var a=L33[i-1]; var b=L33[i]; float len=Vector3.Distance(a,b); if(len<1e-5f) continue;
    float ignora=Mathf.Max(0f,1f-sHand); if(ignora<len){ var ini=Vector3.Lerp(a,b,ignora/len);
     PipaVerse.ObstaculosPipa.PontosMaisPerto(pe,cab,ini,b,out var x,out var y,out _); ms=Mathf.Min(ms,Vector3.Distance(x,y));
    } sHand+=len;
   }
   dCorpo=m; dSeg=ms;
  } }
  var hud=t.GetField("hud",F).GetValue(j); var ht=hud.GetType(); var st=(UnityEngine.UI.Text)ht.GetField("statusText",F).GetValue(hud); var tt=(UnityEngine.UI.Text)ht.GetField("toastText",F).GetValue(hud);
  string status=st!=null&&st.gameObject.activeInHierarchy?st.text:""; string toast=tt!=null&&tt.gameObject.activeInHierarchy?tt.text:"";
  var anc=(Vector3)typeof(PipaVerse.Pipa).GetField("anchor",F).GetValue(pj);
  // T1 etapa 1b: linha da mÃƒÂ£o (comprimento, presa, ponta no chÃƒÂ£o), pedaÃƒÂ§o da pipa (sobraComp) e salto no quadro do corte
  var tm=pj.TrechoMao; float sobra=(float)typeof(PipaVerse.Pipa).GetField("sobraComp",F).GetValue(pj); string tr=tm!=null?$"{tm.Comprimento:F1} {(tm.Presa?1:0)} {(tm.PontaNoChao?1:0)}":"- - -";
  if(tm!=null&&!tinhaTrecho&&nAnt>1){ float mx=0f, mxPrev=0f, mov=0f; bool temPrev=nAnt2==nAnt;
   for(int k=0;k<nAnt;k++){ LPrev[k]=temPrev?LAnt[k]+(LAnt[k]-LAnt2[k]):LAnt[k]; if(temPrev) mov=Mathf.Max(mov,(LAnt[k]-LAnt2[k]).magnitude); }
   for(int i=0;i<PipaVerse.TrechoLinha.N;i++){ float m=1e9f, mp=1e9f; var q=tm.Ponto(i); for(int k=0;k+1<nAnt;k++){ PipaVerse.ObstaculosPipa.PontosMaisPerto(LAnt[k],LAnt[k+1],q,q,out var x,out var y,out _); m=Mathf.Min(m,Vector3.Distance(x,y)); PipaVerse.ObstaculosPipa.PontosMaisPerto(LPrev[k],LPrev[k+1],q,q,out x,out y,out _); mp=Mathf.Min(mp,Vector3.Distance(x,y)); } mx=Mathf.Max(mx,m); mxPrev=Mathf.Max(mxPrev,mp); }
   log.AppendLine($"# CORTE: linha da mÃƒÂ£o {(tm.ComprimentoAlvo>0f?tm.ComprimentoAlvo:tm.Comprimento):F1} m (corda nasce com {tm.Comprimento:F1} m), pedaÃƒÂ§o da pipa {sobra:F1} m, linha antes {linhaAnt:F1} m; maior salto de ponto da linha da mÃƒÂ£o no corte = {mx:F3} m (contra o quadro anterior); movimento normal da linha por quadro antes do corte = {mov:F3} m; salto contra a linha do quadro anterior seguindo o prÃƒÂ³prio movimento = {(temPrev?mxPrev.ToString("F3"):"-")} m"); }
  tinhaTrecho=tm!=null; { var lr0=pj.Linha; nAnt2=nAnt; System.Array.Copy(LAnt,LAnt2,33); nAnt=lr0!=null&&lr0.enabled?Mathf.Min(lr0.positionCount,33):0; if(nAnt>1) lr0.GetPositions(LAnt); else nAnt2=0; if(pj.Active) linhaAnt=pj.lineLength; }
  bool ativo=cruz||cont||pj.EngateEm!=null||pj.state==PipaVerse.EstadoPipa.Cortada||tm!=null; if(ativo) ultAtivo=agora;
  if(!(ativo||agora-ultAtivo<3.0||agora-ultLento>=0.5)) return; ultLento=agora; nq++;
  log.AppendLine($"{agora-t0:F3} | {pj.state} {(pj.EngateEm!=null?pj.EngateEm.owner:"-")} {(cruz?1:0)} {tc:F2} | {pj.lineLength:F1} {pj.tension:F1} {pj.position.y-anc.y:F1} | {pj.lineWear:F2} {(par!=null?par.lineWear:0f):F2} | {dl:F2} {dp:F2} | {pj.position.x:F1},{pj.position.y:F1},{pj.position.z:F1} | {PipaVerse.Audio.SomLinhaCortando.Toques} {cb.Cortes} {cb.SaidasSemCorte} | {dCorpo:F2} {dSeg:F2} {idxMin} {maoMin:F2} | {(par!=null?par.owner+":"+par.state:"-")} | {status} | {toast.Replace('\n',' ')} | {tr} {sobra:F1}");
  if((nq&63)==0) System.IO.File.WriteAllText(Arq,log.ToString()); } }











