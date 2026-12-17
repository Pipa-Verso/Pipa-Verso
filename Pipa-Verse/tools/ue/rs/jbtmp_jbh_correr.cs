// 26/11/2026 (ANDAR_NPCS): põe UM OU MAIS NPCs para CORRER DE VERDADE em linha reta e SEGURA a ordem. Só no Play de teste; não grava nada no jogo.
// Por que existe: o jb_correr.cs chama PersonagemMovel.Ir uma vez; com o empinador de pipa no ar a Missão manda outro Ir de passeio a 0,8 m/s
// (Demo/Missao.cs:1012, PassearEmpinadores, EspacoPipas.PASSEIO_VEL) e ele volta a ANDAR — a janela de corrida das 04:06 mediu 0,80 m/s.
// Aqui a ordem é reposta a cada 0,25 s (tempo real) e sempre que outro sistema a trocar, até chegar, até o tempo acabar ou até outra ordem entrar.
// 5 70 Empinador seg=14 n=2 reta=1.5 tag=E1b = "<velocidade m/s> <distância m> <parte do nome>[ ts=<0.1…1>][ seg=<segundos reais, padrão 45>][ tag=<relatório, padrão ult>][ n=<quantos, padrão 1>]"
// Escolhe os n NPCs mais perto do jogador (até 40 m) com PersonagemMovel no NavMesh, fora de assento. O RUMO (direita, esquerda, frente ou trás da
// câmera) é o do primeiro: aquele cujo caminho no NavMesh é RETO (comprimento ≤ 1,15 × a distância); os outros vão no MESMO rumo (correm lado a lado)
// se o caminho deles também for reto — senão ficam de fora. Devolve "indo: <nome do primeiro> | ..." (o formato do jb_correr) ou o motivo.
// No fim grava medidas/jbh_correr_<tag>.txt, uma linha por corredor: velocidade real máxima e mediana, segundos de jogo acima de 3 m/s, quantas
// vezes a ordem foi reposta porque alguém a trocou, e CORREU / NÃO CORREU. ts= põe a câmera lenta; o medidor (jb_npcs ts=) é quem a devolve.
using UnityEngine; using UnityEngine.AI; using UnityEditor; using System.Globalization; using System.Reflection; using System.Collections.Generic;
public static class Script { const string ARG = "5 70 Empinador seg=14 n=2 reta=1.5 tag=E1b";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/";
  static readonly FieldInfo fReal = typeof(PipaVerse.Personagem).GetField("nomeReal", BindingFlags.NonPublic | BindingFlags.Instance);
  class Cor { public PipaVerse.Demo.PersonagemMovel m; public Vector3 destino, posAnt; public float acima3; public int repostas; public bool fim; public string porque = "tempo"; public readonly List<float> vs = new List<float>(); }
  static readonly List<Cor> cs = new List<Cor>(); static float vel, tAnt, retaMax = 1.15f; static double fim, prox; static string tag, id;
  static bool Reto(PipaVerse.Demo.PersonagemMovel m, Vector3 dir, float dist, out Vector3 destino, out float sobra) {
    destino = Vector3.zero; sobra = float.MaxValue; var p0 = m.transform.position; var caminho = new NavMeshPath();
    if (!NavMesh.SamplePosition(p0 + dir * dist, out var h, 3f, m.agente.areaMask)) return false;
    if (!NavMesh.CalculatePath(p0, h.position, m.agente.areaMask, caminho) || caminho.status != NavMeshPathStatus.PathComplete) return false;
    float comp = 0f; for (int c = 1; c < caminho.corners.Length; c++) comp += Vector3.Distance(caminho.corners[c - 1], caminho.corners[c]);
    float reta = Vector3.Distance(p0, h.position); if (reta < dist * 0.8f) return false;
    destino = h.position; sobra = comp / Mathf.Max(0.1f, reta); return true; }
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var a = ARG.Split(new[] { ' ' }, 3); if (a.Length < 3) return "uso: <vel> <dist> <nome>[ ts=x][ seg=s][ tag=t][ n=k]";
    var ci = CultureInfo.InvariantCulture; tag = "ult"; vel = float.Parse(a[0], ci); float dist = float.Parse(a[1], ci), seg = 45f, ts = -1f; int quantos = 1; string filtro = a[2];
    retaMax = 1.15f; for (int volta = 0; volta < 5; volta++) { int ie = filtro.LastIndexOf(' '); if (ie < 0) break; string ult = filtro.Substring(ie + 1);
      if (ult.StartsWith("ts=")) ts = float.Parse(ult.Substring(3), ci); else if (ult.StartsWith("seg=")) seg = float.Parse(ult.Substring(4), ci); else if (ult.StartsWith("tag=")) tag = ult.Substring(4); else if (ult.StartsWith("n=")) quantos = Mathf.Clamp(int.Parse(ult.Substring(2)), 1, 6); else if (ult.StartsWith("reta=")) retaMax = float.Parse(ult.Substring(5), ci); else break;
      filtro = filtro.Substring(0, ie); }
    var j = PipaVerse.Jogador.Atual; var cam = Camera.main; if (j == null || cam == null) return "sem Jogador/câmera";
    var cand = new List<(float d, PipaVerse.Demo.PersonagemMovel m)>();
    foreach (var m in Object.FindObjectsByType<PipaVerse.Demo.PersonagemMovel>(FindObjectsSortMode.None)) {
      if (m == null || !m.isActiveAndEnabled || !m.name.Contains(filtro) || m.personagem == null || m.agente == null || !m.agente.enabled || !m.agente.isOnNavMesh) continue;
      string real = "-"; try { real = fReal.GetValue(m.personagem) as string ?? "-"; } catch { }
      if (real.Contains("sent") || real.Contains("cadeira") || real.Contains("levantar")) continue;
      float d = (m.transform.position - j.transform.position).sqrMagnitude; if (d < 40f * 40f) cand.Add((d, m)); }
    cand.Sort((x, y) => x.d.CompareTo(y.d));
    if (cand.Count == 0) return "ninguém com \"" + filtro + "\" a até 40 m do jogador (com PersonagemMovel no NavMesh e fora de assento)";
    var lado = cam.transform.right; lado.y = 0f; lado.Normalize(); var frente = cam.transform.forward; frente.y = 0f; frente.Normalize();
    var dirs = new[] { lado, -lado, frente, -frente }; var nomes = new[] { "direita", "esquerda", "frente", "trás" };
    int rumo = -1; float sobra0 = float.MaxValue; Vector3 dest0 = Vector3.zero;
    for (int k = 0; k < 4; k++) if (Reto(cand[0].m, dirs[k], dist, out var dk, out var sk) && sk < sobra0) { sobra0 = sk; dest0 = dk; rumo = k; }
    if (rumo < 0 || sobra0 > retaMax) return "não partiu: " + cand[0].m.name + " — nenhum rumo com " + dist.ToString("F0", ci) + " m RETOS no NavMesh" + (rumo >= 0 ? " (o melhor dá " + sobra0.ToString("F2", ci) + "× a reta)" : "");
    cs.Clear(); cs.Add(new Cor { m = cand[0].m, destino = dest0 }); string outros = "";
    for (int i = 1; i < cand.Count && cs.Count < quantos; i++) if (Reto(cand[i].m, dirs[rumo], dist, out var di, out var si) && si <= retaMax) { cs.Add(new Cor { m = cand[i].m, destino = di }); outros += ", " + cand[i].m.name; }
    foreach (var c in cs) { c.m.Ir(c.destino, vel); c.posAnt = c.m.transform.position; }
    try { System.IO.File.WriteAllLines(PASTA + "jbh_correr_ids.txt", cs.ConvertAll(c => c.m.personagem.GetInstanceID().ToString() + ";" + c.m.name)); } catch { }   // 26/11: o corredor EXATO para o jbr_corrida ("=corredor1", "=corredor2"…)
    if (ts > 0f) Time.timeScale = Mathf.Clamp(ts, 0.1f, 1f);
    tAnt = Time.time; fim = EditorApplication.timeSinceStartup + seg; prox = EditorApplication.timeSinceStartup + 0.25;
    System.IO.File.Delete(PASTA + "jbh_correr_" + tag + ".txt");
    id = System.Guid.NewGuid().ToString(); SessionState.SetString("jbh_correr", id); EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return $"indo: {cs[0].m.name} | a {Mathf.Sqrt(cand[0].d):F1} m do jogador, {vel:F1} m/s por {dist:F0} m RETOS para a {nomes[rumo]} da câmera (caminho {sobra0:F2}× a reta), ordem segurada por {seg:F0} s; corredores {cs.Count}{outros}";
  }
  static void Fim(string porque) { EditorApplication.update -= Tick; var sb = new System.Text.StringBuilder(); int correram = 0;
    foreach (var c in cs) { c.vs.Sort(); float max = c.vs.Count > 0 ? c.vs[c.vs.Count - 1] : 0f, med = c.vs.Count > 0 ? c.vs[c.vs.Count / 2] : 0f; bool ok = c.acima3 >= 2f; if (ok) correram++;
      sb.Append($"{(c.m != null ? c.m.name : "?")}: velocidade real máxima {max:F2} m/s, mediana {med:F2} m/s, {c.acima3:F1} s de jogo acima de 3 m/s, ordem reposta {c.repostas}×; fim: {(c.fim ? c.porque : porque)} — " + (ok ? "CORREU" : "NÃO CORREU") + "\n"); }
    System.IO.File.WriteAllText(PASTA + "jbh_correr_" + tag + ".txt", $"CORRERAM {correram} de {cs.Count}\n" + sb); }
  static void Tick() {
    if (SessionState.GetString("jbh_correr", "") != id || !EditorApplication.isPlaying) { Fim("Play saiu ou outra ordem entrou"); return; }
    float dtj = Time.time - tAnt; bool mede = dtj > 1e-4f; if (mede) tAnt = Time.time;
    bool repor = EditorApplication.timeSinceStartup >= prox; if (repor) prox = EditorApplication.timeSinceStartup + 0.25; int vivos = 0;
    foreach (var c in cs) { if (c.fim || c.m == null) continue;
      if (mede) { var d = c.m.transform.position - c.posAnt; d.y = 0f; float v = d.magnitude / dtj; if (v < 15f) { c.vs.Add(v); if (v > 3f) c.acima3 += dtj; } c.posAnt = c.m.transform.position; }
      var falta = c.destino - c.m.transform.position; falta.y = 0f; if (falta.magnitude < 1.5f) { c.fim = true; c.porque = "chegou"; continue; }
      vivos++; var ag = c.m.agente; if (ag == null || !ag.enabled || !ag.isOnNavMesh) continue;
      bool trocaram = Mathf.Abs(ag.speed - vel) > 0.05f || (ag.hasPath && (ag.destination - c.destino).sqrMagnitude > 1f);
      if (trocaram || repor) { if (trocaram) c.repostas++; c.m.Ir(c.destino, vel); } }
    if (vivos == 0) { Fim("chegaram"); return; }
    if (EditorApplication.timeSinceStartup > fim) Fim("tempo");
  }
}
