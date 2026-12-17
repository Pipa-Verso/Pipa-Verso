// t04_prova2 (12/11 Fase B, rodada 2): igual ao t04_prova, mais: (1) fecha o diálogo aberto (na Fase B a câmera ficou presa no
// diálogo do Digo "Esse é o Marreco" e as fotos não mostraram o nado); (2) mede também VEL_JOGO = média de Jogador.speed (m/s em
// tempo de JOGO: o Jogo roda no máx. 3 passos de 1/60 s por quadro, Jogo.cs:16, então com o editor a ~14 fps o mundo anda a ~0,7x
// do relógio) e o fps; (3) fotos em fotos/t04_r2_*.png; (4) no fim devolve o jogador à posição inicial. Saída: prova2.txt.
// t04 (12/11/2026, Eduardo: "Para nadar, está muito lento") — PROVA dentro de um Play já aberto com a ReeloCity carregada.
// Não entra/sai do Play, não grava nada além do relatório e das fotos. Retorna na hora; a sequência (~110 s) roda sozinha
// (EditorApplication.update). Resultado: tools/agentes_12-11/t04_nado/prova.txt (linha "FIM" no fim) + fotos/t04_*.png.
// Sequência: desliga o ragdoll (armadilha do teleporte na água, memória pipa-verse-embaixo-dagua), teleporta para o lago
// (-112,-232); com os valores ANTIGOS (1,3/1,9 m/s; submerso 0,81 m/s) e depois com os NOVOS (Resources/ajustes_nado.json)
// mede nado normal, Shift, submerso e submerso+Shift: velocidade média (m/s, só deslocamento para a frente) e "mão na puxada"
// (velocidade no mundo da mão debaixo d'água enquanto vai para trás em relação ao corpo: ≈ 0 = sem deslizar).
using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Reflection; using System.Globalization;
public static class Script {
 const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t04_nado/";
 static readonly Vector3 LAGO = new Vector3(-112f, 0f, -232f);
 class Passo { public string nome; public float dur; public System.Action ini; public System.Action<float> tick; }
 static List<Passo> passos = new List<Passo>(); static int ip; static float tIni; static double limite;
 static System.Text.StringBuilder log = new System.Text.StringBuilder();
 static PipaVerse.Jogador J => Object.FindFirstObjectByType<PipaVerse.Jogador>();

 public static string Run() {
  if (!Application.isPlaying) return "ERRO fora do Play";
  if (J == null) return "ERRO sem Jogador (cidade carregada?)";
  if (AguaMundo(LAGO) == null) return "ERRO sem água em " + LAGO;
  passos.Clear(); log.Clear(); ip = -1; pos0 = J.transform.position;
  var jg = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var fd = typeof(PipaVerse.Jogo).GetField("dialogo", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
  var dlg = fd != null ? fd.GetValue(jg) as PipaVerse.Demo.Dialogo : null; bool tinha = dlg != null && dlg.Ativo; if (tinha) dlg.Cancelar();
  if (dlg != null && dlg.Ativo) return "ERRO: diálogo continua aberto (rode db_modo_livre.cs e fechar_dialogo.cs antes)";
  diag = $"diálogo aberto no início={tinha} (fechado); EmCena={PipaVerse.Historia.MotorHistoria.EmCena}";
  Add("semcorpo", 0.2f, () => {
    var s = ""; foreach (var m in J.GetComponents<MonoBehaviour>()) { var n = m.GetType().Name; if (n == "CorpoAtivo" || n == "SensorImpactoMundo" || n == "QuedaAltura") { m.enabled = false; s += n + " off; "; } }
    var cj = GameObject.Find("CorpoAtivo_Jogador"); if (cj) { cj.SetActive(false); s += "CorpoAtivo_Jogador off"; } L("semcorpo: " + s); });
  foreach (var val in new[] { "antes", "depois" }) {
   Add("valores_" + val, 0.1f, () => Valores(val));
   foreach (var modo in new[] { "sup", "supS", "sub", "subS" }) {
    string m = modo, v = val;
    Add("lago_" + v + "_" + m, 3.0f, () => { var mg = J.GetComponent<PipaVerse.Mergulho>(); if (mg != null) mg.Cancelar(); PipaVerse.Jogo.DirTeste = null;
        float ag = AguaMundo(LAGO).Value; J.Teleportar(new Vector3(LAGO.x, ag - 1.0f, LAGO.z)); });
    bool sub = m.StartsWith("sub");
    Add("aquece_" + v + "_" + m, sub ? 5.5f : 2.5f, () => Comecar(m), null);
    Add("mede_" + v + "_" + m, 5.0f, () => Zerar(), dt => Amostrar(v + "_" + m));
    Add("fim_" + v + "_" + m, 0.1f, () => Relatar(v + "_" + m, m));
   }
  }
  Add("solta", 0.1f, () => { PipaVerse.Jogo.DirTeste = Vector3.zero; PipaVerse.Jogo.CorrerTeste = false; PipaVerse.Jogo.PularTeste = true; });
  Add("sobe", 6f, null);
  Add("FIM", 0.1f, () => { PipaVerse.Jogo.DirTeste = null; Valores("depois"); J.Teleportar(pos0); L(diag); L("FIM (jogador devolvido)"); });
  limite = EditorApplication.timeSinceStartup + 300;
  EditorApplication.update -= U; EditorApplication.update += U;
  System.IO.File.WriteAllText(PASTA + "prova2.txt", "rodando...\n");
  return "t04_prova iniciada (~110 s); ler tools/agentes_12-11/t04_nado/prova2.txt até aparecer FIM";
 }
 static float? AguaMundo(Vector3 p) => PipaVerse.AguaMundo.Nivel(p);
 static void Add(string n, float d, System.Action i, System.Action<float> t = null) => passos.Add(new Passo { nome = n, dur = d, ini = i, tick = t });
 static void L(string s) { log.AppendLine($"[{Time.time:F1}] {s}"); System.IO.File.WriteAllText(PASTA + "prova2.txt", log.ToString()); Debug.Log("[t04] " + s); }

 static void U() {
  if (!Application.isPlaying || EditorApplication.timeSinceStartup > limite) { EditorApplication.update -= U; PipaVerse.Jogo.DirTeste = null; L("ABORTADO (saiu do Play ou passou do tempo) FIM"); return; }
  try {
   if (ip < 0 || Time.time - tIni >= passos[ip].dur) {
    ip++; if (ip >= passos.Count) { EditorApplication.update -= U; return; }
    tIni = Time.time; passos[ip].ini?.Invoke();
   } else passos[ip].tick?.Invoke(Time.time - tIni);
  } catch (System.Exception e) { EditorApplication.update -= U; PipaVerse.Jogo.DirTeste = null; L("ERRO " + passos[ip].nome + ": " + e + " FIM"); }
 }

 static void Valores(string qual) {
  var a = PipaVerse.AjustesNado.Atual; float k = Escala();
  if (qual == "antes") {
   a.superficie = 1.3f; a.superficieSprint = 1.9f; a.aceleracao = 2.5f; a.frenagem = 1.8f;
   a.naturalCrawl = 1.3f / k; a.ritmoMin = 0.7f; a.ritmoMax = 1.5f;                       // ritmo antigo do crawl = speed / 1,3 (0,7..1,5)
   a.submerso = 0.9f * 0.897f; a.submersoSprint = a.submerso; a.passadaSubmerso = a.submerso * 1.2f;   // antigo: 0,9·empurra, ritmo 1, sem Shift
  } else { var n = PipaVerse.AjustesNado.Carregar(); foreach (var f in typeof(PipaVerse.AjustesNado).GetFields()) f.SetValue(a, f.GetValue(n)); }
  L($"VALORES {qual}: k(escala corpo)={k:F3} sup={a.superficie} supS={a.superficieSprint} naturalCrawl={a.naturalCrawl:F3} ritmo {a.ritmoMin}..{a.ritmoMax} sub={a.submerso:F3} subS={a.submersoSprint:F3} passadaSub={a.passadaSubmerso:F3}");
 }
 static float Escala() { var pe = typeof(PipaVerse.Jogador).GetProperty("EscalaCorpo", BindingFlags.Instance | BindingFlags.NonPublic); return pe != null ? (float)pe.GetValue(J) : 1f; }

 static Vector3 dir, pos0; static float agua; static string diag = "";
 static void Comecar(string m) {
  var pos = J.transform.position; agua = AguaMundo(pos) ?? pos.y;
  float melhor = -1f; Vector3 md = Vector3.right;
  for (int a = 0; a < 360; a += 10) {
   var d = Quaternion.Euler(0, a, 0) * Vector3.forward; float s;
   for (s = 1f; s < 80f; s += 1f) { var q = pos + d * s; var nv = AguaMundo(q); if (nv == null) break;
    if (!Physics.Raycast(new Vector3(q.x, nv.Value + 0.3f, q.z), Vector3.down, out var h, 40f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) break;
    if (nv.Value - h.point.y < 1.6f) break; }
   if (s > melhor) { melhor = s; md = d; } }
  dir = md; PipaVerse.Jogo.DirTeste = dir; PipaVerse.Jogo.CorrerTeste = m.EndsWith("S");
  if (m.StartsWith("sub")) PipaVerse.Jogo.MergulharTeste = true;
  L($"{m}: nadando={J.Nadando} dir={dir.ToString("F2")} água funda à frente={melhor} m");
 }
 static float dist, tempo, somaMao, nMao, pico, tAnt, somaVJ, nVJ, tReal0; static int fr0; static int amostras; static bool temAnt, foto; static Vector3 pAnt, hLAnt, hRAnt; static HashSet<string> anims = new HashSet<string>();
 static void Zerar() { dist = tempo = somaMao = nMao = pico = somaVJ = nVJ = 0f; tReal0 = Time.realtimeSinceStartup; fr0 = Time.frameCount; amostras = 0; temAnt = false; foto = false; anims.Clear(); }
 static void Amostrar(string rot) {
  var j = J; var an = j.personagem != null ? j.personagem.Animator : null; if (an == null || !an.isHuman) return;
  Transform hl = an.GetBoneTransform(HumanBodyBones.LeftHand), hr = an.GetBoneTransform(HumanBodyBones.RightHand);
  float t = Time.time; var pos = j.transform.position;
  if (temAnt && t - tAnt > 0.0001f) {
   float dtt = t - tAnt; var dp = pos - pAnt; dp.y = 0f; float vb = Vector3.Dot(dp, dir) / dtt;
   if (vb > 0f) dist += Vector3.Dot(dp, dir); tempo += dtt; amostras++; if (vb > pico) pico = vb;
   foreach (var (h, ant) in new[] { (hl, hLAnt), (hr, hRAnt) }) {
    var dh = h.position - ant; float vh = Vector3.Dot(new Vector3(dh.x, 0f, dh.z), dir) / dtt;
    if (h.position.y < agua - 0.06f && vh - vb < -0.3f) { somaMao += vh; nMao++; } } }
  var mgA = j.GetComponent<PipaVerse.Mergulho>(); if (mgA == null || !mgA.Submerso) { somaVJ += j.speed; nVJ++; }
  pAnt = pos; hLAnt = hl.position; hRAnt = hr.position; tAnt = t; temAnt = true; anims.Add(j.personagem.Animacao ?? "-");
  if (!foto && t - tIni > 2.5f) { foto = true; ScreenCapture.CaptureScreenshot(PASTA + "fotos/t04_r2_" + rot + ".png"); }
 }
 static void Relatar(string rot, string m) {
  var mg = J.GetComponent<PipaVerse.Mergulho>();
  L($"MEDIDA {rot}: VELOCIDADE_MEDIA={(tempo > 0 ? dist / tempo : 0):F2} m/s (dist {dist:F2} m em {tempo:F2} s, pico {pico:F2}, {amostras} amostras) " +
    $"VEL_JOGO(Jogador.speed, só superfície)={(nVJ > 0 ? somaVJ / nVJ : float.NaN):F2} m/s fps={(Time.frameCount - fr0) / Mathf.Max(0.01f, Time.realtimeSinceStartup - tReal0):F0} " +
    $"MAO_NA_PUXADA={(nMao > 0 ? somaMao / nMao : float.NaN):F2} m/s (n={nMao}) nadando={J.Nadando} submerso={mg?.Submerso} anims={string.Join(",", anims)} foto=fotos/t04_r2_{rot}.png");
 }
}
