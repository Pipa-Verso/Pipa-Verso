// 13/11/2026 (t19 — RODADA 3 da prova). Igual à prova2 (que PASSOU nos raspões e na frente devagar), saída em rodada3/.
// O que esta rodada confere: com a correção da rodada 3 (Pedalar.cs:503, o contato logo depois de uma batida real não a desfaz),
// DEPOIS_parede_frente80_forte (9 m/s de frente) tem que CAIR ("CAIU/desceu"); os raspões continuam na bike sem perder velocidade.
// 12/11/2026 23:xx (t19 — RODADA 2 da prova). A prova 1 (22:41) foi INVÁLIDA: "não montou" em 5 de 7 cenários. Causa: no 2º
// cenário (ANTES, Shift) a bike saiu do corredor de 5 m a 10 m/s e bateu de frente no fim dele (z=313; batida_real=True, CAIU); os
// cenários seguintes chamaram AlternarMontar 0,4 s depois do teleporte, com o jogador ainda na queda (Pedalar.cs:210 recusa com
// j.congelado / !j.grounded) — e a prova passava para o próximo na hora, sem esperar. Além disso o corredor tinha só 5 m e o trecho
// medido (3,5 s a 4,5 m/s = 15 m) era quase todo FORA dele. Esta versão:
//  • espera o jogador levantar (até 12 s) e tenta montar a cada 0,5 s; só mede montado de verdade (Ativo e fase Andando);
//  • corredor: entre os 5 mais perto dos quiosques, o MAIS COMPRIDO; o cenário de raspão termina ao sair do corredor (+1 m) —
//    solta as teclas e zera a velocidade, então nunca bate no fim; as medidas (vel. min/média, tempo parado) são SÓ dentro do corredor;
//  • a BMX é posta com Bicicleta.Estacionar (tira o estado de tombada da queda anterior);
//  • relógio fixo 1/60 s (Time.captureDeltaTime): com o editor a ~13 fps a bike andava ~0,45 m por quadro e cada toque na parede
//    era um passo grande; com o relógio fixo é como num PC a 60 fps (o que o Eduardo joga);
//  • fecha fala aberta (Dialogo.Cancelar) se aparecer.
// Saída: t19_bike_parede/rodada2/prova2_resultado.txt e rodada2/vigia_<cenário>.txt; fotos t19_r2_*.png em historia/cap2/missao/fotos.
using UnityEngine; using UnityEditor; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
using System.Reflection; using System.Linq; using System.Collections.Generic;
public static class Script {
 const string ARG = "@ARG@";
 const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t19_bike_parede/rodada3/";
 const string FOTOS = "D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/missao/fotos/";
 // corredorzinho do vídeo: achado no Play (corredor de 1,0–2,6 m entre paredes altas mais perto dos quiosques do parque do vídeo),
 // ou passado no ARG como "ax;ay;az;bx;by;bz" (entrada A e saída B no centro do corredor)
 static Vector3 CA, CB;
 static bool AcharCorredor(out string info) {
  var qs = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(t => t.name.StartsWith("Quiosque")).Select(t => t.position).ToList();
  var centro = qs.Count > 0 ? qs.Aggregate(Vector3.zero, (x, y) => x + y) / qs.Count : Jog().transform.position;
  var pts = new List<(Vector3 p, Vector3 eixo)>();
  for (float x = centro.x - 250; x < centro.x + 250; x += 1f) for (float z = centro.z - 250; z < centro.z + 250; z += 1f) {
   if (!Physics.Raycast(new Vector3(x, centro.y + 60, z), Vector3.down, out var hc, 140f, ~0, QueryTriggerInteraction.Ignore) || hc.normal.y < 0.9f) continue;
   var p = hc.point + Vector3.up * 0.8f;
   foreach (var d in new[] { Vector3.right, Vector3.forward }) {
    var perp = new Vector3(d.z, 0, d.x);
    if (!Physics.Raycast(p, d, out var a1, 2.6f, ~0, QueryTriggerInteraction.Ignore) || !Physics.Raycast(p, -d, out var a2, 2.6f, ~0, QueryTriggerInteraction.Ignore)) continue;
    float w = a1.distance + a2.distance; if (w < 1.0f || w > 2.6f) continue;
    var p2 = p + Vector3.up * 1.7f; if (!Physics.Raycast(p2, d, 3f, ~0, QueryTriggerInteraction.Ignore) || !Physics.Raycast(p2, -d, 3f, ~0, QueryTriggerInteraction.Ignore)) continue;
    if (Physics.Raycast(p, perp, 5f, ~0, QueryTriggerInteraction.Ignore) || Physics.Raycast(p, -perp, 5f, ~0, QueryTriggerInteraction.Ignore)) continue;
    pts.Add((hc.point + d * (a1.distance - a2.distance) * 0.5f, perp));
   }
  }
  var grupos = new List<List<(Vector3 p, Vector3 eixo)>>();
  foreach (var q in pts) { var g = grupos.FirstOrDefault(gg => gg[0].eixo == q.eixo && gg.Any(r => (r.p - q.p).sqrMagnitude < 4f)); if (g == null) grupos.Add(new List<(Vector3, Vector3)> { q }); else g.Add(q); }
  var bons = grupos.Where(g => g.Count >= 8).OrderBy(g => qs.Count == 0 ? 0 : qs.Min(q => (q - g[0].p).magnitude)).ToList();
  info = $"quiosques={qs.Count} pontos={pts.Count} corredores={bons.Count}";
  if (bons.Count == 0) return false;
  float Comp(List<(Vector3 p, Vector3 eixo)> g) { var ee = g[0].eixo; var ps = g.Select(q => Vector3.Dot(q.p - g[0].p, ee)).ToList(); return ps.Max() - ps.Min(); }
  var gr = bons.Take(5).OrderByDescending(g => Comp(g)).First(); var e = gr[0].eixo; var o = gr[0].p;
  var ord = gr.OrderBy(q => Vector3.Dot(q.p - o, e)).ToList(); CA = ord[0].p; CB = ord[ord.Count - 1].p;
  return true;
 }
 const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

 class Cen { public string nome; public bool antiga; public Vector3 p; public Vector3 dir; public float v0; public bool shift; public float dur; public bool foto; }
 static List<Cen> fila; static int idx; static int etapa; static float tEt; static Cen c;
 static System.Text.StringBuilder log = new System.Text.StringBuilder(), res = new System.Text.StringBuilder();
 static float tEspera, tTenta; static Vector3 ant; static float tAnt, vMin, vMax, dist, tParado, tDentro, distDentro; static int quadros; static bool fotoFeita; static Key[] teclas = new Key[0];

 static PipaVerse.Jogador Jog() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); return (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j); }
 static FieldInfo FV => typeof(PipaVerse.Pedalar).GetField("v", F);
 static FieldInfo FY => typeof(PipaVerse.Pedalar).GetField("yaw", F);
 static Vector3 Chao(Vector3 p) { var o = p + Vector3.up * 1.5f; return Physics.Raycast(o, Vector3.down, out var h, 5f, ~0, QueryTriggerInteraction.Ignore) ? h.point + Vector3.up * 0.03f : p; }
 static Vector3 Gira(Vector3 d, float g) => Quaternion.Euler(0, g, 0) * d;

 public static string Run() {
  if (ARG == "ler") return System.IO.File.Exists(PASTA + "prova2_resultado.txt") ? System.IO.File.ReadAllText(PASTA + "prova2_resultado.txt") : "sem resultado ainda";
  if (!Application.isPlaying) return "fora do Play";
  string info = "corredor do ARG";
  var ci = System.Globalization.CultureInfo.InvariantCulture; var pa = ARG.Split(';');
  if (pa.Length == 6) { CA = new Vector3(float.Parse(pa[0], ci), float.Parse(pa[1], ci), float.Parse(pa[2], ci)); CB = new Vector3(float.Parse(pa[3], ci), float.Parse(pa[4], ci), float.Parse(pa[5], ci)); }
  else if (!AcharCorredor(out info)) return "não achei corredor: " + info;
  var dC = CB - CA; dC.y = 0; float comp = dC.magnitude; dC.Normalize();
  fila = new List<Cen>();
  foreach (bool a in new[] { true, false }) {
   string r = a ? "ANTES" : "DEPOIS";
   // 1) corredor: entra a 4,5 m/s (W) apontando 12° para a parede da esquerda — raspão
   fila.Add(new Cen { nome = r + "_corredor_raspao12_W", antiga = a, p = CA + dC * 0.5f, dir = Gira(dC, -12f), v0 = 4.5f, dur = 3.5f, foto = true });
   // 2) corredor: 25° para a parede da direita, com Shift (7 m/s)
   fila.Add(new Cen { nome = r + "_corredor_raspao25_Shift", antiga = a, p = CA + dC * 0.5f, dir = Gira(dC, 25f), v0 = 7f, shift = true, dur = 2.5f });
   // 3) de frente devagar (85°, 3 m/s): para encostado, NÃO cai
   fila.Add(new Cen { nome = r + "_parede_frente85_devagar", antiga = a, p = CA + dC * Mathf.Min(3f, comp * 0.5f), dir = Gira(dC, -85f), v0 = 3f, dur = 1.5f });
  }
  // 4) batida forte de frente (80°, 9 m/s, Shift): só esta pode derrubar (regra nova)
  fila.Add(new Cen { nome = "DEPOIS_parede_frente80_forte", antiga = false, p = CA + dC * Mathf.Min(3f, comp * 0.5f) + Gira(dC, 90f) * 0.0f, dir = Gira(dC, -80f), v0 = 9f, shift = true, dur = 1.5f });
  idx = -1; etapa = 9; res.Clear();
  res.AppendLine($"corredor A={CA} B={CB} comprimento={comp:F1} m ({info})");
  System.IO.Directory.CreateDirectory(PASTA); Time.captureDeltaTime = 1f / 60f;
  EditorApplication.update -= Passo; EditorApplication.update += Passo;
  InputSystem.onBeforeUpdate -= Teclas; InputSystem.onBeforeUpdate += Teclas;
  return $"prova3 t19 iniciada: {fila.Count} cenários (~{fila.Sum(x => x.dur + 1.6f):F0} s de jogo). Depois: ARG=ler";
 }

 static void Teclas() {
  var kb = Keyboard.current; if (kb == null) return;
  if (!Application.isPlaying) { InputSystem.onBeforeUpdate -= Teclas; return; }
  if (InputState.currentUpdateType == InputUpdateType.Dynamic) InputState.Change(kb, new KeyboardState(teclas), InputUpdateType.Dynamic);
 }

 static void Fim() {
  teclas = new Key[0]; PipaVerse.Pedalar.BatidaAntigaTeste = false; Time.captureDeltaTime = 0f;
  EditorApplication.update -= Passo;
  System.IO.File.WriteAllText(PASTA + "prova2_resultado.txt", res.ToString());
 }

 static void Passo() {
  if (!Application.isPlaying) { Fim(); return; }
  var jog = Jog(); var pd = jog.GetComponent<PipaVerse.Pedalar>(); float t = Time.time;
  switch (etapa) {
   case 9: // próximo cenário: tira da bike e põe no ponto
    idx++; if (idx >= fila.Count) { res.AppendLine("FIM"); Fim(); return; }
    c = fila[idx]; teclas = new Key[0];
    if (pd.Ativo) pd.Desmontar();
    etapa = 8; tEt = t; tEspera = t; break;
   case 8: // espera o jogador levantar de uma queda (congelado / fora do chão) — até 12 s
    if ((jog.congelado || pd.Ativo) && t - tEspera < 12f) return;
    if (jog.congelado) res.AppendLine(c.nome + ": jogador ainda congelado após 12 s (queda?) — tentando assim mesmo");
    jog.Teleportar(Chao(c.p)); etapa = 1; tEt = t; tTenta = -9f; break;
   case 1: // 0,4 s depois: traz a BMX livre e monta
    if (t - tEt < 0.4f) return;
    var p = Chao(c.p); if (Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>() is PipaVerse.Demo.Dialogo dl && dl.Ativo) { dl.Cancelar(); res.AppendLine(c.nome + ": fala aberta fechada"); }
    var b = PipaVerse.Bicicleta.Todos.Where(x => x != null && !x.Montada).OrderBy(x => (x.transform.position - p).sqrMagnitude).FirstOrDefault();
    if (b == null) { res.AppendLine(c.nome + ": SEM BIKE"); etapa = 9; return; }
    var d = c.dir; d.y = 0; d.Normalize();
    if (pd.Ativo) { etapa = 2; tEt = t; break; }
    if (t - tTenta < 0.5f) return;
    tTenta = t;
    b.Estacionar(p, PipaVerse.Tri.YawDe(d)); jog.Teleportar(p); Physics.SyncTransforms();   // como na prova 1 (no corredor estreito, nunca 0,6 m para dentro da parede)
    if (pd.AlternarMontar(true)) { etapa = 2; tEt = t; break; }
    if (t - tEt > 10f) { res.AppendLine($"{c.nome}: PROVA INVÁLIDA — não montou em 10 s (congelado={jog.congelado} noChão={jog.grounded})"); etapa = 9; }
    return;
   case 2: // montou (0,3 s): velocidade de chegada, tecla W (e Shift) de verdade, grava quadro a quadro
    if (t - tEt < 0.7f || pd.Animando) { if (t - tEt > 8f) { res.AppendLine(c.nome + ": PROVA INVÁLIDA — não terminou de montar"); etapa = 9; } return; }
    PipaVerse.Pedalar.BatidaAntigaTeste = c.antiga;
    FV.SetValue(pd, c.v0);
    teclas = c.shift ? new[] { Key.W, Key.LeftShift } : new[] { Key.W };
    ant = jog.transform.position; tAnt = t; vMin = 99; vMax = 0; dist = 0; tParado = 0; tDentro = 0; distDentro = 0; quadros = 0; fotoFeita = false;
    log.Clear(); log.AppendLine("t(s)\tdt\tx\tz\tv_interna\tvel_medida\tyaw\tna_bike\tbatida_real");
    etapa = 3; tEt = t; break;
   case 3:
    float dt = t - tAnt; if (dt <= 1e-5f) return; tAnt = t;
    var pos = jog.transform.position; var dd = pos - ant; dd.y = 0; ant = pos;
    float vm = dd.magnitude / dt; quadros++; dist += dd.magnitude;
    bool naBike = pd.Ativo; float vi = naBike ? (float)FV.GetValue(pd) : 0f; float yw = naBike ? (float)FY.GetValue(pd) * Mathf.Rad2Deg : 0f;
    bool real = Time.time - pd.UltimoImpactoReal < 0.3f;
    log.AppendLine($"{t - tEt:F3}\t{dt:F3}\t{pos.x:F2}\t{pos.z:F2}\t{vi:F2}\t{vm:F2}\t{yw:F1}\t{naBike}\t{real}");
    var dCo = CB - CA; dCo.y = 0; float compC = dCo.magnitude; dCo.Normalize(); float sC = Vector3.Dot(pos - CA, dCo);
    bool corredor = c.nome.Contains("corredor"), dentro = sC >= 0f && sC <= compC;
    if (t - tEt > 0.15f && (!corredor || dentro)) { vMin = Mathf.Min(vMin, vm); vMax = Mathf.Max(vMax, vm); if (vm < 0.3f) tParado += dt; tDentro += dt; distDentro += dd.magnitude; }
    if (corredor && sC > compC + 1f && naBike) { log.AppendLine($"  saiu do corredor (s={sC:F1} m de {compC:F1}) — fim do cenário, v zerada (não bate no fim)"); FV.SetValue(pd, 0f); teclas = new Key[0]; c.dur = Mathf.Min(c.dur, t - tEt); }
    if (c.foto && !fotoFeita && t - tEt > 0.9f) { fotoFeita = true; ScreenCapture.CaptureScreenshot(FOTOS + "t19_r3_" + c.nome + ".png"); }
    if (t - tEt < c.dur) return;
    teclas = new Key[0];
    System.IO.File.WriteAllText(PASTA + "vigia_" + c.nome + ".txt", log.ToString());
    res.AppendLine($"{c.nome}: v0={c.v0:F1} DENTRO do corredor/encostado: vel_medida min={vMin:F2} max={vMax:F2} m/s, {distDentro:F1} m em {tDentro:F2} s (média {(tDentro > 0 ? distDentro / tDentro : 0):F2} m/s), parado {tParado:F2} s | total andou {dist:F1} m, " +
                   $"v_interna_fim={(pd.Ativo ? (float)FV.GetValue(pd) : 0f):F2}, {(pd.Ativo ? "na bike" : "CAIU/desceu")}, quadros={quadros}");
    System.IO.File.WriteAllText(PASTA + "prova2_resultado.txt", res.ToString());
    PipaVerse.Pedalar.BatidaAntigaTeste = false;
    etapa = 9; tEt = t; break;
  }
 }
}
