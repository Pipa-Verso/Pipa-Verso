// 13/11/2026 (t17 — RODADA 3 da prova: deslize do pé). A prova2 (00:55) mediu a velocidade certa (2,00/5,14/2,60/6,20) mas o
// "deslize" saiu 1–6 m/s até no ANTES: o apoio era detectado só pela altura da PONTA do pé (osso Toes), que também passa baixa no
// balanço → o balanço entrava como apoio. Esta versão grava também o TORNOZELO (osso Foot) de cada pé e o quadril, a 60 Hz, em
// rodada3/med3_<trecho>.txt; a conta é feita fora (python agentes_12-11/t17_andar/rodada3/analisa_pe.py): apoio = tornozelo E ponta
// a ≤ 3 cm das suas alturas mínimas (pé chato no chão), deslize = velocidade do meio do pé no mundo durante o apoio.
// 12/11/2026 23:xx (t17 — RODADA 2 da prova). A prova 1 (22:40) mediu velocidade real = 70 % da pedida em TODOS os trechos
// (andar 2,0→1,37; 2,6→1,81; correr 5,2→3,64; 6,2→4,41) e deslize do pé de 1–4 m/s até no ANTES aprovado. Causa da medida, não do
// jogo: o Jogo dá no máximo 3 passos fixos de 1/60 s por quadro (Jogo.cs:16 MAX_STEPS=3, :455) — com o editor a ~13 fps (dt ≈ 0,072 s)
// o corpo anda 0,05 s por quadro (o log mostra exatamente 0,130 m/quadro a 2,6 m/s) enquanto o Animator e o Time.time andam 0,072 s:
// corpo a 70 % e a animação 1,44× adiantada = pé "escorregando" na medida. Esta versão usa relógio fixo de 1/60 s
// (Time.captureDeltaTime = 1/60 durante a prova; volta a 0 no fim): cada quadro = 1 passo fixo, corpo e animação no mesmo tempo, como
// num PC a 60 fps. Amostra a 60 Hz → o apoio do pé fica bem definido. Resto igual à prova 1 (mesmo ponto: 770,75; 0,50; 38,08).
// Saída: tools/agentes_12-11/t17_andar/rodada2/ (prova2_resumo.txt, med_*.txt, fotos/). Não entra/sai do Play, não grava nada.
// 12/11/2026 (t17 andar/correr) — PROVA dentro de um Play já aberto com a cidade carregada (não entra/sai do Play, não grava nada).
// Roda 4 trechos em linha reta (Jogo.DirTeste/CorrerTeste, sem teclado), cada um voltando ao ponto de partida:
//   antes_andar (2,0) · antes_correr (5,2) · depois_andar (2,6) · depois_correr (6,2)
// "antes" = os números antigos escritos nos ParametrosMovimento do Play (com o código novo, a 2,0/5,2 a animação toca a 1×, igual ao jogo antigo).
// Mede: velocidade real (m/s, deslocamento/tempo), passos por segundo e o deslize do pé no apoio (m/s) de cada pé; 2 fotos por trecho.
// No fim devolve andar=2,6/correr=6,2 e o jogador ao ponto de partida.
// Uso: bash rs.sh t17_prova.cs 60 (começa; ~40 s) · depois  sed "s#@ARG@#ler#" ... ou rode t17_prova_ler (ARG ler) — ver ARG abaixo.
using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Linq;
public static class Script {
  const string ARG = "@ARG@";   // "ler" = devolve o resumo; qualquer outra coisa (ou o próprio @ARG@) = roda a prova
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t17_andar/rodada3/";
  struct A { public float t, x, y, z, lx, ly, lz, rx, ry, rz, sp, ax, ay, az, bx, by, bz; public string an; }
  struct Trecho { public string nome; public bool correr; public float andar, corr; }
  static readonly Trecho[] TR = {
    new Trecho { nome = "antes_andar", correr = false, andar = 2.0f, corr = 5.2f },
    new Trecho { nome = "antes_correr", correr = true, andar = 2.0f, corr = 5.2f },
    new Trecho { nome = "depois_andar", correr = false, andar = 2.6f, corr = 6.2f },
    new Trecho { nome = "depois_correr", correr = true, andar = 2.6f, corr = 6.2f } };
  static int idx; static float dur, t0, ultT, pausaAte; static int fotos; static Vector3 inicio, dirM; static float livre;
  static List<A> am = new List<A>(); static System.Text.StringBuilder res = new System.Text.StringBuilder();
  static System.Globalization.CultureInfo ci = System.Globalization.CultureInfo.InvariantCulture;

  public static string Run() {
    if (ARG == "ler") return System.IO.File.Exists(PASTA + "prova3_resumo.txt") ? System.IO.File.ReadAllText(PASTA + "prova3_resumo.txt") : "sem resumo ainda";
    if (!Application.isPlaying) return "fora do Play";
    var jog = PipaVerse.Jogador.Atual; if (jog == null) return "sem jogador";
    System.IO.Directory.CreateDirectory(PASTA + "fotos");
    { var pp = new Vector3(770.75f, 0.50f, 38.08f); var ped = jog.GetComponent<PipaVerse.Pedalar>(); if (ped != null && ped.Ativo) ped.Desmontar(); jog.Teleportar(pp); Physics.SyncTransforms(); }
    inicio = new Vector3(770.75f, 0.50f, 38.08f);
    Time.captureDeltaTime = 1f / 60f;
    // direção com mais espaço livre (esfera de 0,4 m na altura da cintura, até 80 m)
    livre = 0f; dirM = Vector3.forward;
    for (int k = 0; k < 16; k++) { var d = Quaternion.Euler(0f, k * 22.5f, 0f) * Vector3.forward; float L = Physics.SphereCast(inicio + Vector3.up * 0.9f, 0.4f, d, out var hh, 80f, ~0, QueryTriggerInteraction.Ignore) ? hh.distance : 80f; if (L > livre) { livre = L; dirM = d; } }
    res.Clear(); res.AppendLine($"t17 prova {System.DateTime.Now:HH:mm:ss} inicio={inicio} dir={dirM} livre={livre:F1} m");
    idx = -1; Proximo(jog);
    EditorApplication.update -= Q; EditorApplication.update += Q;
    return $"prova3 t17 começou (relógio 1/60) (livre {livre:F1} m); ~{4 * 8} s. Depois: ARG ler";
  }
  static void Valores(PipaVerse.Jogador jog, float a, float c) {
    var ap = jog.GetComponent<PipaVerse.GTA4.AplicadorMovimento>(); if (ap != null && ap.parametros != null) { ap.parametros.andar = a; ap.parametros.correr = c; }
    jog.andar = a; jog.correr = c;
  }
  static void Proximo(PipaVerse.Jogador jog) {
    idx++; am.Clear(); fotos = 0; t0 = -1f; ultT = -1f;
    PipaVerse.Jogo.DirTeste = null; PipaVerse.Jogo.CorrerTeste = false;
    jog.Teleportar(inicio); jog.facing = PipaVerse.Tri.YawDe(dirM); jog.transform.rotation = PipaVerse.Tri.Rot(jog.facing);
    if (idx >= TR.Length) { Valores(jog, 2.6f, 6.2f); return; }
    var tr = TR[idx]; Valores(jog, tr.andar, tr.corr);
    float v = tr.correr ? tr.corr : tr.andar;
    dur = Mathf.Clamp((livre - 4f) / v + 1.0f, 3f, 7f);
    pausaAte = Time.time + 0.6f;   // assenta no chão parado antes de sair
    try { var jg = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = typeof(PipaVerse.Jogo).GetField("rig", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).GetValue(jg) as PipaVerse.CameraRig;
      var lado = Quaternion.Euler(0f, 65f, 0f) * dirM; if (rig != null) rig.yaw = Mathf.Atan2(lado.x, -lado.z); } catch { }
  }
  static Transform Pe(Animator a, bool esq) {
    var t = a.GetBoneTransform(esq ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);
    return t != null ? t : a.GetBoneTransform(esq ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
  }
  static void Q() {
    var jog = PipaVerse.Jogador.Atual;
    if (!Application.isPlaying || jog == null) { EditorApplication.update -= Q; Time.captureDeltaTime = 0f; PipaVerse.Jogo.DirTeste = null; PipaVerse.Jogo.CorrerTeste = false; Gravar(); return; }
    if (idx >= TR.Length) { EditorApplication.update -= Q; Time.captureDeltaTime = 0f; res.AppendLine("fim: andar=" + jog.andar + " correr=" + jog.correr + " (relógio do jogo devolvido)"); Gravar(); return; }
    float t = Time.time; if (t == ultT) return; ultT = t;
    if (t < pausaAte) return;
    var tr = TR[idx];
    if (t0 < 0f) { t0 = t; PipaVerse.Jogo.CorrerTeste = tr.correr; PipaVerse.Jogo.DirTeste = dirM; }
    float tt = t - t0;
    if ((fotos == 0 && tt >= 2.2f) || (fotos == 1 && tt >= 2.45f)) { fotos++; ScreenCapture.CaptureScreenshot(PASTA + "fotos/t17_" + tr.nome + "_" + fotos + ".png"); }
    var an = jog.personagem != null ? jog.personagem.Animator : null;
    if (an != null) { Transform l = Pe(an, true), r = Pe(an, false);
      if (l != null && r != null) { var pos = jog.transform.position;
        var la = an.GetBoneTransform(HumanBodyBones.LeftFoot).position; var ra = an.GetBoneTransform(HumanBodyBones.RightFoot).position;
        am.Add(new A { t = tt, x = pos.x, y = pos.y, z = pos.z, lx = l.position.x, ly = l.position.y, lz = l.position.z, rx = r.position.x, ry = r.position.y, rz = r.position.z, sp = jog.speed, an = jog.personagem.Animacao, ax = la.x, ay = la.y, az = la.z, bx = ra.x, by = ra.y, bz = ra.z }); } }
    if (tt >= dur) { Resumo(tr); Proximo(jog); }
  }
  static void Resumo(Trecho tr) {
    var sb = new System.Text.StringBuilder();
    foreach (var a in am) sb.AppendLine(string.Format(ci, "{0:F3} pos {1:F3} {2:F3} {3:F3} pe_e {4:F3} {5:F3} {6:F3} pe_d {7:F3} {8:F3} {9:F3} speed {10:F2} anim {11} tor_e {12:F3} {13:F3} {14:F3} tor_d {15:F3} {16:F3} {17:F3}", a.t, a.x, a.y, a.z, a.lx, a.ly, a.lz, a.rx, a.ry, a.rz, a.sp, a.an, a.ax, a.ay, a.az, a.bx, a.by, a.bz));
    System.IO.File.WriteAllText(PASTA + "med3_" + tr.nome + ".txt", sb.ToString());
    var reg = am.Where(a => a.t >= 1.2f).ToList();   // regime: já acelerou (aceleração 14 m/s² → < 0,5 s)
    res.AppendLine($"== {tr.nome} (pedido andar={tr.andar} correr={tr.corr}, {(tr.correr ? "correndo" : "andando")}) amostras={reg.Count}");
    if (reg.Count < 10) { res.AppendLine("   poucas amostras"); return; }
    float dt = reg[reg.Count - 1].t - reg[0].t;
    float dist = new Vector2(reg[reg.Count - 1].x - reg[0].x, reg[reg.Count - 1].z - reg[0].z).magnitude;
    res.AppendLine(string.Format(ci, "   velocidade_real={0:F2} m/s ({1:F2} m em {2:F2} s; pedida {4:F2}) · animacao={3}", dist / dt, dist, dt, string.Join(",", reg.Select(a => a.an).Distinct()), tr.correr ? tr.corr : tr.andar));
    foreach (bool esq in new[] { true, false }) {
      float minY = reg.Min(a => (esq ? a.ly : a.ry) - a.y);
      var desl = new List<float>(); var frente = new List<float>(); int apoios = 0; bool emApoio = false;
      for (int i = 1; i < reg.Count; i++) {
        var a = reg[i]; var b = reg[i - 1]; float ddt = a.t - b.t; if (ddt <= 0f) continue;
        bool apoio = (esq ? a.ly : a.ry) - a.y <= minY + 0.02f;   // ponta do pé a ≤ 2 cm da mais baixa = apoiado
        if (apoio && !emApoio) apoios++; emApoio = apoio;
        if (apoio) { float vx = (esq ? a.lx - b.lx : a.rx - b.rx) / ddt, vz = (esq ? a.lz - b.lz : a.rz - b.rz) / ddt; desl.Add(new Vector2(vx, vz).magnitude); frente.Add(vx * dirM.x + vz * dirM.z); }
      }
      float med = desl.Count > 0 ? desl.OrderBy(v => v).ElementAt(desl.Count / 2) : -1f;
      float fr = frente.Count > 0 ? frente.OrderBy(v => v).ElementAt(frente.Count / 2) : 0f;
      res.AppendLine(string.Format(ci, "   pe_{0}: apoios={1} ({2:F2} passos/s desse pe) deslize_no_apoio mediana={3:F3} m/s (na direcao do passo {4:+0.000;-0.000} m/s)", esq ? "esq" : "dir", apoios, apoios / dt, med, fr));
    }
    Gravar();
  }
  static void Gravar() { System.IO.File.WriteAllText(PASTA + "prova3_resumo.txt", res.ToString()); }
}
