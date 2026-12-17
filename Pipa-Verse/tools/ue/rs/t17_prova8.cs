// 13/11/2026 (t17 — PROVA 8: de ONDE vem o pé escorregando do andar_jogador). Mesmo método da PROVA 5 (abaixo), sem fotos, com 3
// passadas de ANDAR (2,6 m/s) no mesmo trecho: (1) normal; (2) PesNoChao DESLIGADO; (3) PesNoChao + ContatosJogadorGenies DESLIGADOS
// (= o clipe puro no avatar). Grava também o tempo do clipe, o quadril e o estado do PesNoChao em todo quadro. Religa tudo no fim.
// Saída: tools/agentes_12-11/t17_andar/rodada8_andar/ (prova8_resumo.txt, med8_<trecho>.txt). Análise: python rodada8_andar/analisa8.py
// --- (texto original da prova 5) ---
// 13/11/2026 (t17 — PROVA 5, "t17 você não me mostrou"). Prova VISUAL do deslize do pé no ANDAR (2,6 m/s) e, para comparar, no
// CORRER (6,2 m/s). Roda DENTRO de um Play já aberto com a cidade (db_modo_livre + fechar_dialogo antes); não entra/sai do Play, não
// grava .cs/cena/save, não cria câmera (usa a câmera DO JOGO: CameraRig.retrato, o mesmo enquadramento fixo do -conferir).
//  1. Procura perto do jogador um trecho RETO de calçada (nome do colisor/material com "calcad"; senão piso/praça; senão rua),
//     plano (desnível ≤ 3 cm em 13 m), SECO (AguaMundo.Nivel), sem obstáculo na altura do corpo, com lugar livre ao lado para a câmera.
//  2. Cada trecho: jogador no início, virado para o caminho; câmera do jogo FIXA de lado, a 0,6 m do chão e 2,6 m do caminho (o chão
//     não mexe na foto → o que mexe é o pé); relógio fixo 1/60 (Time.captureDeltaTime, como a prova3); cartão "Clique para jogar"
//     escondido (Jogo.revisaoFotos, como t27_prova5); TECLAS REAIS pelo Input System (mesmo método do a9_zb.cs: estado do teclado
//     escrito no onBeforeUpdate Dynamic): D (câmera de lado → D anda para a direita da tela) e D+Shift no correr.
//  3. Sequência de fotos (ScreenCapture, tamanho da Game view, ≤ 2560x1440): ANDAR 1 foto a cada 2 quadros (30/s) por 1,4 s = 42 fotos;
//     CORRER 1 foto por quadro (60/s) por 0,7 s = 42 fotos — pega pelo menos um apoio inteiro de cada pé.
//  4. Registra TODO quadro (60 Hz): corpo, tornozelo (osso Foot) e ponta (osso Toes) dos 2 pés no mundo; e para cada foto a matriz da
//     câmera (projeção × mundo→câmera) e o tamanho da tela — a montagem (monta.py, fora do Unity) marca o pé na foto por essa matriz.
//     A foto pedida num update sai no FIM do quadro seguinte: a amostra ligada à foto é a do quadro seguinte (o log traz os 2 números
//     de quadro para conferir: amostra = pedida + 1).
//  5. Fim: teclas soltas, relógio do jogo devolvido (captureDeltaTime 0), câmera e cartão devolvidos, andar=2,6/correr=6,2, jogador
//     parado no INÍCIO do trecho (calçada seca, conferida).
// Saída: tools/agentes_12-11/t17_andar/rodada5/ (prova5_resumo.txt, med5_<trecho>.txt, cam5_<trecho>.txt, fotos/t17p5_<trecho>_NN.png)
// Uso: bash rs.sh t17_prova5.cs 90  (≈ 15 s de jogo; o resumo termina com a linha "FIM")
using UnityEngine; using UnityEditor; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
using System.Collections.Generic; using System.Linq; using System.Text; using System.Reflection;
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t17_andar/rodada8_andar/";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  const int MASK = ~((1 << 8) | (1 << 9) | (1 << 10) | (1 << 11) | (1 << 12));   // mesma máscara de chão do t27_prova5
  const float ACEL = 14f;                    // aceleração do jogador (med3: 0,23 m/s por quadro de 1/60)
  const float CAM_ALT = 0.6f, CAM_DIST = 2.6f, CAMINHO = 13f, PASSO_AMOSTRA = 0.5f, DESNIVEL = 0.03f;
  struct Trecho { public string nome; public bool correr; public float v, j0, j1, dur; public int cada; public bool semPes, semContatos; }
  static readonly Trecho[] TR = {   // j0 > dur: sem fotos
    new Trecho { nome = "andar", correr = false, v = 2.6f, j0 = 1.3f, j1 = 2.7f, dur = 2.9f, cada = 99999 },
    new Trecho { nome = "andar_semPesNoChao", correr = false, v = 2.6f, j0 = 1.3f, j1 = 2.7f, dur = 2.9f, cada = 99999, semPes = true },
    new Trecho { nome = "andar_semPes_semContatos", correr = false, v = 2.6f, j0 = 1.3f, j1 = 2.7f, dur = 2.9f, cada = 99999, semPes = true, semContatos = true } };
  static readonly List<(Behaviour b, bool en)> desligados = new List<(Behaviour, bool)>();
  static void Religar() { foreach (var (b, en) in desligados) if (b != null) b.enabled = en; desligados.Clear(); }
  static void Desligar(Behaviour b) { if (b == null) return; desligados.Add((b, b.enabled)); b.enabled = false; }
  static PipaVerse.PesNoChao PesDoJogador(PipaVerse.Jogador jog) {
    foreach (var p in Object.FindObjectsByType<PipaVerse.PesNoChao>(FindObjectsSortMode.None)) if (p.raiz == jog.transform) return p; return null; }
  // músculos da pose que o avatar do jogador TEM neste quadro (depois de tudo: clipe + IK), para comparar com a curva do clipe no tclip
  static HumanPoseHandler hph; static Avatar hphAv; static HumanPose hp = new HumanPose(); static int[] mIdx;
  static readonly string[] MNOMES = { "Left Upper Leg Front-Back", "Right Upper Leg Front-Back", "Left Lower Leg Stretch", "Right Lower Leg Stretch", "Left Foot Up-Down", "Right Foot Up-Down", "Left Upper Leg Twist In-Out", "Right Upper Leg Twist In-Out" };
  static string Musculos(Animator an) {
    if (an == null || an.avatar == null || !an.avatar.isHuman) return " av nenhum";
    if (hph == null || hphAv != an.avatar) { hph = new HumanPoseHandler(an.avatar, an.transform); hphAv = an.avatar; mIdx = MNOMES.Select(n => System.Array.IndexOf(HumanTrait.MuscleName, n)).ToArray(); }
    hph.GetHumanPose(ref hp);
    var sb = new StringBuilder(" av ").Append(an.avatar.name.Replace(' ', '_')).Append(" mus");
    foreach (var i in mIdx) sb.Append(' ').Append(i >= 0 ? hp.muscles[i].ToString("F4", ci) : "?");
    sb.Append(string.Format(ci, " corpo {0:F4} {1:F4} {2:F4} rot {3:F4} {4:F4} {5:F4} {6:F4}", hp.bodyPosition.x, hp.bodyPosition.y, hp.bodyPosition.z, hp.bodyRotation.x, hp.bodyRotation.y, hp.bodyRotation.z, hp.bodyRotation.w));
    return sb.ToString();
  }
  static string EstadoPes(PipaVerse.PesNoChao p) {
    if (p == null) return "pes nenhum";
    System.Func<string, string> g = n => { var f = typeof(PipaVerse.PesNoChao).GetField(n, F); var v = f == null ? null : f.GetValue(p); return v is float x ? x.ToString("F4", ci) : (v == null ? "?" : v.ToString()); };
    return "pes " + (p.enabled ? "on" : "off") + " peso " + g("peso") + " offQ " + g("offQuadril") + " apE " + g("apoioE") + " apD " + g("apoioD") + " tzE " + g("tornozeloE") + " tzD " + g("tornozeloD") + " cal " + g("calibrado");
  }
  static float XMeio(Trecho tr) => tr.v * (tr.j0 + tr.j1) * 0.5f - tr.v * tr.v / (2f * ACEL);   // onde o corpo está no meio da janela

  static Vector3 S, dirM, lado; static float yawMov, yaw0, pitch0, dist0; static bool pp0;
  static int idx, fase, nFoto, kFrame; static float t0, ultT, pausaAte, pararAte;
  static string fotoPend; static int fotoPendQ; static StringBuilder med = new StringBuilder(), cam = new StringBuilder(), res = new StringBuilder();
  static Key[] teclas = new Key[0]; static bool encerrar;
  static System.Globalization.CultureInfo ci = System.Globalization.CultureInfo.InvariantCulture;
  static Transform jogT;

  static PipaVerse.CameraRig Rig() { var jg = Object.FindFirstObjectByType<PipaVerse.Jogo>(); return jg == null ? null : typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(jg) as PipaVerse.CameraRig; }
  static void Cartao(bool esconder) { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var f = typeof(PipaVerse.Jogo).GetField("revisaoFotos", F); if (f != null && j != null) f.SetValue(j, esconder); }
  static bool DoJogador(Collider c) => jogT != null && c.transform.IsChildOf(jogT);

  // ---------------------------------------------------------------- superfície
  static readonly Dictionary<Collider, int> cacheClasse = new Dictionary<Collider, int>(); static readonly Dictionary<Collider, string> cacheNome = new Dictionary<Collider, string>();
  static int Classe(Collider c) {
    if (cacheClasse.TryGetValue(c, out int k)) return k;
    var sb = new StringBuilder(c.name); if (c.transform.parent != null) sb.Append(' ').Append(c.transform.parent.name);
    var r = c.GetComponent<Renderer>(); if (r != null) foreach (var m in r.sharedMaterials) if (m != null) sb.Append(' ').Append(m.name);
    string nome = sb.ToString(), n = nome.ToLowerInvariant();
    if (c is TerrainCollider) k = -1;
    else if (n.Contains("calcad") || n.Contains("calçad") || n.Contains("passeio")) k = 3;
    else if (n.Contains("grama") || n.Contains("grass") || n.Contains("campo") || n.Contains("terra") || n.Contains("agua") || n.Contains("água") || n.Contains("lago") || n.Contains("water")) k = -1;
    else if (n.Contains("piso") || n.Contains("praca") || n.Contains("praça") || n.Contains("concreto") || n.Contains("cimento") || n.Contains("ladrilho")) k = 2;
    else if (n.Contains("rua") || n.Contains("asfalt") || n.Contains("estrada") || n.Contains("avenida")) k = 1;
    else k = 0;
    cacheClasse[c] = k; cacheNome[c] = nome; return k;
  }
  // chão logo abaixo de p (raio de p+sobe até p−desce), ignorando o próprio jogador e triggers
  static bool Chao(Vector3 p, float sobe, float desce, out RaycastHit h) {
    h = default; bool ok = false; float best = float.MaxValue;
    foreach (var x in Physics.RaycastAll(p + Vector3.up * sobe, Vector3.down, sobe + desce, MASK, QueryTriggerInteraction.Ignore))
      if (!DoJogador(x.collider) && x.distance < best) { best = x.distance; h = x; ok = true; }
    return ok;
  }
  static bool Livre(Vector3 o, float raio, Vector3 d, float L) {
    foreach (var x in Physics.SphereCastAll(o, raio, d, L, MASK, QueryTriggerInteraction.Ignore)) if (!DoJogador(x.collider)) return false;
    return true;
  }
  static bool Seco(Vector3 p) { return !(PipaVerse.GTA4.ObjetoDeRua.NivelAgua(p, out float nv) && nv > p.y - 0.05f); }
  // testa o caminho reto a partir de s na direção d; devolve -1 se não serve, senão quantas amostras são de calçada; lado da câmera em ld
  static int Caminho(Vector3 s, Vector3 d, int minClasse, out Vector3 ld, out string sup) {
    ld = Vector3.zero; sup = "";
    int boas = 0; var nomes = new HashSet<string>();
    for (float x = 0f; x <= CAMINHO + 0.01f; x += PASSO_AMOSTRA) {
      var q = s + d * x;
      if (!Chao(q, 0.8f, 0.8f, out var h)) return -1;
      if (Mathf.Abs(h.point.y - s.y) > DESNIVEL) return -1;
      int c = Classe(h.collider); if (c < minClasse || c < 0) return -1;
      if (c == 3) boas++; nomes.Add(cacheNome[h.collider]);
    }
    if (!Seco(s) || !Seco(s + d * CAMINHO * 0.5f) || !Seco(s + d * CAMINHO)) return -1;
    if (!Livre(s + Vector3.up * 0.95f, 0.3f, d, CAMINHO) || !Livre(s + Vector3.up * 0.35f, 0.2f, d, CAMINHO)) return -1;
    var perp = new Vector3(-d.z, 0f, d.x);
    foreach (var sg in new[] { 1f, -1f }) {
      var lv = perp * sg; bool ok = true;
      foreach (var tr in TR) {
        var m = s + d * XMeio(tr) + Vector3.up * CAM_ALT; var c = m + lv * CAM_DIST;
        if (!Livre(m, 0.15f, lv, CAM_DIST + 0.3f) || Physics.CheckSphere(c, 0.3f, MASK, QueryTriggerInteraction.Ignore)) { ok = false; break; }
        foreach (float dx in new[] { -1.8f, 0f, 1.8f }) { var alvo = s + d * (XMeio(tr) + dx) + Vector3.up * 0.1f; var v = alvo - c;
          foreach (var x in Physics.RaycastAll(c, v.normalized, v.magnitude, MASK, QueryTriggerInteraction.Ignore)) if (!DoJogador(x.collider)) { ok = false; break; } if (!ok) break; }
        if (!ok) break;
      }
      if (ok) { ld = lv; sup = string.Join(" | ", nomes.Take(4)); return boas; }
    }
    return -1;
  }
  static string Procurar(Vector3 seed) {
    // pontos de chão em grade até 160 m do jogador, no nível da rua (±3 m), superfície com classe ≥ 0 e 2,2 m livres em cima
    var cand = new List<(Vector3 p, int c, float d)>();
    for (float dx = -160f; dx <= 160f; dx += 3f) for (float dz = -160f; dz <= 160f; dz += 3f) {
      float dd = Mathf.Sqrt(dx * dx + dz * dz); if (dd > 160f) continue;
      var hs = Physics.RaycastAll(new Vector3(seed.x + dx, seed.y + 15f, seed.z + dz), Vector3.down, 30f, MASK, QueryTriggerInteraction.Ignore).Where(x => !DoJogador(x.collider)).OrderBy(x => x.distance).ToArray();
      for (int i = 0; i < hs.Length; i++) {
        if (i > 0 && hs[i - 1].point.y - hs[i].point.y < 2.2f) continue;
        if (Mathf.Abs(hs[i].point.y - seed.y) > 3f) break;
        int c = Classe(hs[i].collider); if (c >= 1) cand.Add((hs[i].point, c, dd)); break;
      }
    }
    res.AppendLine($"  procura: {cand.Count} pontos de chão pavimentado (calçada {cand.Count(x => x.c == 3)}, piso/praça {cand.Count(x => x.c == 2)}, rua {cand.Count(x => x.c == 1)}) até 160 m");
    foreach (int minC in new[] { 3, 2, 1 }) {
      var lista = cand.Where(x => x.c >= minC).OrderBy(x => x.d).Take(150).ToList();
      int melhor = -1; Vector3 bS = Vector3.zero, bD = Vector3.zero, bL = Vector3.zero; string bSup = "";
      foreach (var cd in lista) {
        for (int a = 0; a < 72; a++) {
          var d = Quaternion.Euler(0f, a * 5f, 0f) * Vector3.forward;
          int b = Caminho(cd.p, d, minC == 3 ? 2 : minC, out var ld, out var sup);
          if (b > melhor) { melhor = b; bS = cd.p; bD = d; bL = ld; bSup = sup; }
          if (melhor >= (int)(CAMINHO / PASSO_AMOSTRA) + 1) break;
        }
        if (melhor >= (int)(CAMINHO / PASSO_AMOSTRA) + 1) break;
      }
      if (melhor >= 0) {
        S = bS; dirM = bD; lado = bL;
        string tipo = minC == 3 ? "CALÇADA" : minC == 2 ? "PISO/PRAÇA" : "RUA (atenção: trânsito)";
        return $"  lugar: {tipo}, início {S.ToString("F2")} direção {dirM.ToString("F2")} câmera do lado {lado.ToString("F2")}; {melhor}/{(int)(CAMINHO / PASSO_AMOSTRA) + 1} amostras de calçada; " +
               $"plano (≤ {DESNIVEL * 100:F0} cm em {CAMINHO:F0} m), seco, livre; superfície: {bSup}";
      }
    }
    return null;
  }

  // ---------------------------------------------------------------- teclas reais (mesmo método do a9_zb.cs)
  static void B() {
    var kb = Keyboard.current; if (kb == null) return;
    if (!Application.isPlaying || encerrar) { InputSystem.onBeforeUpdate -= B; InputState.Change(kb, new KeyboardState(), InputUpdateType.Dynamic); return; }
    if (InputState.currentUpdateType == InputUpdateType.Dynamic) InputState.Change(kb, teclas.Length > 0 ? new KeyboardState(teclas) : new KeyboardState(), InputUpdateType.Dynamic);
  }

  // ---------------------------------------------------------------- prova
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var jog = PipaVerse.Jogador.Atual; if (jog == null) return "sem jogador";
    var rg = Rig(); if (rg == null) return "sem CameraRig";
    var dlg = Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>(); if (dlg != null && dlg.Ativo) return "ABORTADO: diálogo aberto — rode db_modo_livre.cs e fechar_dialogo.cs antes";
    jogT = jog.transform; cacheClasse.Clear(); cacheNome.Clear();
    System.IO.Directory.CreateDirectory(PASTA + "fotos");
    foreach (var f in System.IO.Directory.GetFiles(PASTA + "fotos", "t17p5_*.png")) System.IO.File.Delete(f);
    res.Clear(); res.AppendLine($"t17 prova8 {System.DateTime.Now:HH:mm:ss} jogador em {jog.transform.position.ToString("F2")}; pipa no ar={jog.comPipaNoAr}");
    var seed = jog.transform.position;
    var lug = Procurar(seed);
    if (lug == null) { res.AppendLine("ABORTADO: nenhum trecho reto, plano, seco e pavimentado de 13 m achado até 160 m do jogador (jogador não foi movido)"); res.AppendLine("FIM"); Gravar(); return res.ToString(); }
    res.AppendLine(lug);
    yaw0 = rg.yaw; pitch0 = rg.pitch; dist0 = rg.distancia; pp0 = rg.primeiraPessoa; rg.primeiraPessoa = false;
    // Direita() = (−cos yaw, 0, −sin yaw) = dirM → a tecla D anda pelo caminho
    yawMov = Mathf.Atan2(-dirM.z, -dirM.x);
    Time.captureDeltaTime = 1f / 60f;
    encerrar = false; teclas = new Key[0]; InputSystem.onBeforeUpdate -= B; InputSystem.onBeforeUpdate += B;
    idx = -1; Proximo(jog);
    EditorApplication.update -= Q; EditorApplication.update += Q;
    Gravar();
    return "prova8 t17 começou (relógio 1/60, ~15 s de jogo). " + lug + " — resultado em " + PASTA + "prova8_resumo.txt";
  }
  static void Valores(PipaVerse.Jogador jog, float a, float c) {
    var ap = jog.GetComponent<PipaVerse.GTA4.AplicadorMovimento>(); if (ap != null && ap.parametros != null) { ap.parametros.andar = a; ap.parametros.correr = c; }
    jog.andar = a; jog.correr = c;
  }
  static void Segurar() {
    var rg = Rig(); if (rg == null || idx >= TR.Length) return;
    var tr = TR[idx];
    rg.primeiraPessoa = false; rg.yaw = yawMov;
    rg.retrato = (S + dirM * XMeio(tr) + Vector3.up * CAM_ALT, lado, CAM_DIST);   // câmera do jogo parada, de lado, olhando o caminho
    Cartao(true);
  }
  static void Proximo(PipaVerse.Jogador jog) {
    idx++; fase = 0; nFoto = 0; kFrame = 0; fotoPend = null; t0 = -1f; ultT = -1f; med.Clear(); cam.Clear(); teclas = new Key[0];
    jog.Teleportar(S + Vector3.up * 0.05f); Physics.SyncTransforms();
    jog.facing = PipaVerse.Tri.YawDe(dirM); jog.transform.rotation = PipaVerse.Tri.Rot(jog.facing);
    Valores(jog, 2.6f, 6.2f);
    Religar();
    if (idx >= TR.Length) return;
    if (TR[idx].semPes) Desligar(PesDoJogador(jog));
    if (TR[idx].semContatos) foreach (var c in Object.FindObjectsByType<PipaVerse.Avatares.ContatosJogadorGenies>(FindObjectsSortMode.None)) Desligar(c);
    Segurar();
    pausaAte = Time.time + 1.0f;   // assenta parado, câmera já no lugar
  }
  static void Q() {
    var jog = PipaVerse.Jogador.Atual;
    if (!Application.isPlaying || jog == null) { Encerrar(null, "ABORTADO: Play parou no meio"); return; }
    if (idx >= TR.Length) { Encerrar(jog, null); return; }
    float t = Time.time; if (t == ultT) return; ultT = t;
    var tr = TR[idx];
    Segurar();
    if (fase == 0) { if (t >= pausaAte) { fase = 1; t0 = t; teclas = tr.correr ? new[] { Key.D, Key.LeftShift } : new[] { Key.D }; } return; }
    float tt = t - t0;
    // amostra do quadro que acabou de ser desenhado (se uma foto foi pedida no update anterior, é a foto deste quadro)
    var an = jog.personagem != null ? jog.personagem.Animator : null;
    if (an != null) {
      Transform le = an.GetBoneTransform(HumanBodyBones.LeftFoot), re = an.GetBoneTransform(HumanBodyBones.RightFoot);
      Transform lt = an.GetBoneTransform(HumanBodyBones.LeftToes) ?? le, rt = an.GetBoneTransform(HumanBodyBones.RightToes) ?? re;
      if (le != null && re != null) {
        var p = jog.transform.position;
        string foto = fotoPend ?? "-";
        med.AppendLine(string.Format(ci, "{0:F4} q {1} pos {2:F4} {3:F4} {4:F4} tor_e {5:F4} {6:F4} {7:F4} ponta_e {8:F4} {9:F4} {10:F4} tor_d {11:F4} {12:F4} {13:F4} ponta_d {14:F4} {15:F4} {16:F4} speed {17:F2} anim {18} teclas {19} foto {20}",
          tt, Time.frameCount, p.x, p.y, p.z, le.position.x, le.position.y, le.position.z, lt.position.x, lt.position.y, lt.position.z,
          re.position.x, re.position.y, re.position.z, rt.position.x, rt.position.y, rt.position.z, jog.speed, jog.personagem.Animacao,
          teclas.Length == 0 ? "nenhuma" : string.Join("+", teclas.Select(k => k.ToString())), foto)
          + string.Format(ci, " tclip {0:F4} quadril {1:F4} {2:F4} {3:F4} ", jog.personagem.Tempo, an.GetBoneTransform(HumanBodyBones.Hips).position.x, an.GetBoneTransform(HumanBodyBones.Hips).position.y, an.GetBoneTransform(HumanBodyBones.Hips).position.z)
          + EstadoPes(PesDoJogador(jog)) + Musculos(an));
        if (fotoPend != null) {
          var c = Rig().camera; var vp = c.projectionMatrix * c.worldToCameraMatrix; var sb = new StringBuilder();
          for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) sb.Append(' ').Append(vp[i, j].ToString("R", ci));
          cam.AppendLine(string.Format(ci, "foto {0} pedida_q {1} amostra_q {2} t {3:F4} tela {4} {5} campos {6:F3} {7:F3} {8:F3} vp{9}", fotoPend, fotoPendQ, Time.frameCount, tt,
            c.pixelWidth, c.pixelHeight, c.transform.position.x, c.transform.position.y, c.transform.position.z, sb));
        }
      }
    }
    fotoPend = null;
    if (fase == 1) {
      if (tt >= tr.j0 - 1e-4f && tt <= tr.j1 + 1e-4f) {
        if (kFrame % tr.cada == 0) { nFoto++; fotoPend = $"t17p5_{tr.nome}_{nFoto:00}"; fotoPendQ = Time.frameCount; ScreenCapture.CaptureScreenshot(PASTA + "fotos/" + fotoPend + ".png"); }
        kFrame++;
      }
      if (tt >= tr.dur) { teclas = new Key[0]; fase = 2; pararAte = t + 1.0f; }
      return;
    }
    if (fase == 2 && t >= pararAte) { Resumo(tr); Proximo(jog); }
  }
  static void Resumo(Trecho tr) {
    System.IO.File.WriteAllText(PASTA + "med8_" + tr.nome + ".txt", med.ToString());
    
    // velocidade no regime (janela das fotos) pelas amostras
    var L = med.ToString().Split('\n').Where(l => l.Length > 10).Select(l => l.Split(' ')).Where(a => a.Length > 6).ToList();
    var reg = L.Where(a => { float x = float.Parse(a[0], ci); return x >= tr.j0 && x <= tr.j1; }).ToList();
    string vel = "sem amostras";
    if (reg.Count > 5) {
      System.Func<string[], Vector3> P = a => new Vector3(float.Parse(a[4], ci), 0f, float.Parse(a[6], ci));
      float dt = float.Parse(reg[reg.Count - 1][0], ci) - float.Parse(reg[0][0], ci); float dist = (P(reg[reg.Count - 1]) - P(reg[0])).magnitude;
      float vr = dist / Mathf.Max(dt, 1e-3f);
      vel = string.Format(ci, "velocidade real na janela {0:F2} m/s (pedida {1:F2}) {2}", vr, tr.v, Mathf.Abs(vr - tr.v) <= 0.05f * tr.v ? "OK" : "FORA (±5 %) — foto não vale para o pedido");
    }
    int ruins = cam.ToString().Split('\n').Count(l => l.StartsWith("foto") && !Bate(l));
    res.AppendLine($"== {tr.nome} ({(tr.correr ? "D+Shift" : "D")}, {tr.v:F1} m/s): {nFoto} fotos de {tr.j0:F1} a {tr.j1:F1} s ({(tr.cada == 1 ? "60" : "30")}/s), {L.Count} amostras a 60 Hz; {vel}; " +
      $"animações {string.Join(",", L.Select(a => a.Length > 26 ? a[26] : "?").Distinct())}; fotos com quadro trocado (amostra ≠ pedida+1): {ruins}");
    Gravar();
  }
  static bool Bate(string l) { var a = l.Split(' '); int p = int.Parse(a[3]), s = int.Parse(a[5]); return s == p + 1; }
  static void Encerrar(PipaVerse.Jogador jog, string motivo) {
    EditorApplication.update -= Q;
    Religar();
    Time.captureDeltaTime = 0f; teclas = new Key[0]; encerrar = true;
    var rg = Rig(); if (rg != null) { rg.retrato = null; rg.yaw = yaw0; rg.pitch = pitch0; rg.distancia = dist0; rg.primeiraPessoa = pp0; }
    Cartao(false);
    if (jog != null) { Valores(jog, 2.6f, 6.2f); jog.Teleportar(S + Vector3.up * 0.05f); }
    if (motivo != null) res.AppendLine(motivo);
    res.AppendLine($"FIM {System.DateTime.Now:HH:mm:ss}: teclas soltas, relógio do jogo devolvido, câmera/cartão devolvidos, andar={(jog != null ? jog.andar : 0f)} correr={(jog != null ? jog.correr : 0f)}, " +
      $"jogador parado em {S.ToString("F2")} (calçada seca conferida). Análise: python agentes_12-11/t17_andar/rodada8_andar/analisa8.py");
    Gravar();
  }
  static void Gravar() { System.IO.File.WriteAllText(PASTA + "prova8_resumo.txt", res.ToString()); }
}
