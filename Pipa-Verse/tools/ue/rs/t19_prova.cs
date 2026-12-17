// 12/11/2026 (t19 — bike encostando na parede: desliza, não trava). Roda DENTRO de um Play já aberto com a cidade carregada
// (não entra/sai do Play, não grava nada, não troca o save). ARG: "" = roda a prova inteira (~60 s, sozinha, em segundo plano);
// "ler" = devolve o resultado. Cada cenário roda com a regra ANTIGA (Pedalar.BatidaAntigaTeste = true) e a NOVA, com a tecla W
// (e Shift) de verdade pelo Input System (como a9_zb), velocidade registrada quadro a quadro em t19_bike_parede/vigia_*.txt.
using UnityEngine; using UnityEditor; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
using System.Reflection; using System.Linq; using System.Collections.Generic;
public static class Script {
 const string ARG = "@ARG@";
 const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t19_bike_parede/";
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
  var gr = bons[0]; var e = gr[0].eixo; var o = gr[0].p;
  var ord = gr.OrderBy(q => Vector3.Dot(q.p - o, e)).ToList(); CA = ord[0].p; CB = ord[ord.Count - 1].p;
  return true;
 }
 const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

 class Cen { public string nome; public bool antiga; public Vector3 p; public Vector3 dir; public float v0; public bool shift; public float dur; public bool foto; }
 static List<Cen> fila; static int idx; static int etapa; static float tEt; static Cen c;
 static System.Text.StringBuilder log = new System.Text.StringBuilder(), res = new System.Text.StringBuilder();
 static Vector3 ant; static float tAnt, vMin, vMax, dist, tParado; static int quadros; static bool fotoFeita; static Key[] teclas = new Key[0];

 static PipaVerse.Jogador Jog() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); return (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j); }
 static FieldInfo FV => typeof(PipaVerse.Pedalar).GetField("v", F);
 static FieldInfo FY => typeof(PipaVerse.Pedalar).GetField("yaw", F);
 static Vector3 Chao(Vector3 p) { var o = p + Vector3.up * 1.5f; return Physics.Raycast(o, Vector3.down, out var h, 5f, ~0, QueryTriggerInteraction.Ignore) ? h.point + Vector3.up * 0.03f : p; }
 static Vector3 Gira(Vector3 d, float g) => Quaternion.Euler(0, g, 0) * d;

 public static string Run() {
  if (ARG == "ler") return System.IO.File.Exists(PASTA + "prova_resultado.txt") ? System.IO.File.ReadAllText(PASTA + "prova_resultado.txt") : "sem resultado ainda";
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
  EditorApplication.update -= Passo; EditorApplication.update += Passo;
  InputSystem.onBeforeUpdate -= Teclas; InputSystem.onBeforeUpdate += Teclas;
  return $"prova t19 iniciada: {fila.Count} cenários (~{fila.Sum(x => x.dur + 1.6f):F0} s de jogo). Depois: ARG=ler";
 }

 static void Teclas() {
  var kb = Keyboard.current; if (kb == null) return;
  if (!Application.isPlaying) { InputSystem.onBeforeUpdate -= Teclas; return; }
  if (InputState.currentUpdateType == InputUpdateType.Dynamic) InputState.Change(kb, new KeyboardState(teclas), InputUpdateType.Dynamic);
 }

 static void Fim() {
  teclas = new Key[0]; PipaVerse.Pedalar.BatidaAntigaTeste = false;
  EditorApplication.update -= Passo;
  System.IO.File.WriteAllText(PASTA + "prova_resultado.txt", res.ToString());
 }

 static void Passo() {
  if (!Application.isPlaying) { Fim(); return; }
  var jog = Jog(); var pd = jog.GetComponent<PipaVerse.Pedalar>(); float t = Time.time;
  switch (etapa) {
   case 9: // próximo cenário: tira da bike e põe no ponto
    idx++; if (idx >= fila.Count) { res.AppendLine("FIM"); Fim(); return; }
    c = fila[idx]; teclas = new Key[0];
    if (pd.Ativo) pd.Desmontar();
    jog.Teleportar(Chao(c.p)); etapa = 1; tEt = t; break;
   case 1: // 0,4 s depois: traz a BMX livre e monta
    if (t - tEt < 0.4f) return;
    var p = Chao(c.p);
    var b = PipaVerse.Bicicleta.Todos.Where(x => x != null && !x.Montada).OrderBy(x => (x.transform.position - p).sqrMagnitude).FirstOrDefault();
    if (b == null) { res.AppendLine(c.nome + ": SEM BIKE"); etapa = 9; return; }
    var d = c.dir; d.y = 0; d.Normalize();
    b.transform.SetPositionAndRotation(p, Quaternion.LookRotation(d)); Physics.SyncTransforms();
    if (!pd.AlternarMontar(true)) { res.AppendLine(c.nome + ": não montou"); etapa = 9; return; }
    etapa = 2; tEt = t; break;
   case 2: // montou (0,3 s): velocidade de chegada, tecla W (e Shift) de verdade, grava quadro a quadro
    if (t - tEt < 0.7f || pd.Animando) return;
    PipaVerse.Pedalar.BatidaAntigaTeste = c.antiga;
    FV.SetValue(pd, c.v0);
    teclas = c.shift ? new[] { Key.W, Key.LeftShift } : new[] { Key.W };
    ant = jog.transform.position; tAnt = t; vMin = 99; vMax = 0; dist = 0; tParado = 0; quadros = 0; fotoFeita = false;
    log.Clear(); log.AppendLine("t(s)\tdt\tx\tz\tv_interna\tvel_medida\tyaw\tna_bike\tbatida_real");
    etapa = 3; tEt = t; break;
   case 3:
    float dt = t - tAnt; if (dt <= 1e-5f) return; tAnt = t;
    var pos = jog.transform.position; var dd = pos - ant; dd.y = 0; ant = pos;
    float vm = dd.magnitude / dt; quadros++; dist += dd.magnitude;
    bool naBike = pd.Ativo; float vi = naBike ? (float)FV.GetValue(pd) : 0f; float yw = naBike ? (float)FY.GetValue(pd) * Mathf.Rad2Deg : 0f;
    bool real = Time.time - pd.UltimoImpactoReal < 0.3f;
    log.AppendLine($"{t - tEt:F3}\t{dt:F3}\t{pos.x:F2}\t{pos.z:F2}\t{vi:F2}\t{vm:F2}\t{yw:F1}\t{naBike}\t{real}");
    if (t - tEt > 0.15f) { vMin = Mathf.Min(vMin, vm); vMax = Mathf.Max(vMax, vm); if (vm < 0.3f) tParado += dt; }
    if (c.foto && !fotoFeita && t - tEt > 0.9f) { fotoFeita = true; ScreenCapture.CaptureScreenshot(FOTOS + "t19_" + c.nome + ".png"); }
    if (t - tEt < c.dur) return;
    teclas = new Key[0];
    System.IO.File.WriteAllText(PASTA + "vigia_" + c.nome + ".txt", log.ToString());
    res.AppendLine($"{c.nome}: v0={c.v0:F1} vel_medida min={vMin:F2} max={vMax:F2} m/s, andou {dist:F1} m em {c.dur:F1} s (média {dist / c.dur:F2} m/s), parado {tParado:F2} s, " +
                   $"v_interna_fim={(pd.Ativo ? (float)FV.GetValue(pd) : 0f):F2}, {(pd.Ativo ? "na bike" : "CAIU/desceu")}, quadros={quadros}");
    System.IO.File.WriteAllText(PASTA + "prova_resultado.txt", res.ToString());
    PipaVerse.Pedalar.BatidaAntigaTeste = false;
    etapa = 9; tEt = t; break;
  }
 }
}
