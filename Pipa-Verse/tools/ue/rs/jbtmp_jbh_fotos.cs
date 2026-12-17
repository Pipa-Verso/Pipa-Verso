// 26/11/2026 (ANDAR_NPCS): sequência de 8 fotos com a câmera do jogo PRESA AO NPC (acompanha de lado, a 4 m, na altura do quadril), do lado OPOSTO ao jogador, andando ou correndo.
// Ic_correr correr Empinador_Lívia 2 = "<tag> <andar|correr> <parte do nome>" — o NPC humano mais perto do jogador (até 80 m) cujo nome contém o texto.
// A câmera do jogo é reposta todo quadro em Application.onBeforeRender (depois do CameraRig; nenhuma câmera nova, nenhum RenderTexture) no ponto
// NPC + lado × 4 m, olhando o quadril. O jogador nunca fica entre a câmera e o NPC: o lado começa oposto a ele e a foto é recusada se ele estiver a menos de 1,2 m da linha câmera–NPC. O lado é fixo no mundo (perpendicular ao rumo do NPC no começo); se houver obstáculo entre a câmera e o
// quadril, troca de lado. A foto SÓ é salva com o NPC inteiro no quadro: quadril, os dois pés e a cabeça dentro do viewport (3…97 %), na frente da
// câmera e sem obstáculo. Sem isso a tentativa não conta (até 14 s de tentativas). 8 fotos a cada 0,25 s (tempo real) em
// production/qa/evidence/pedidos_2026-11-23/p04_npcs/jb_seq_<tag>_<n>.png. Esconder o HUD antes (p04_hud esconder).
// Grava medidas/jb_seq_<tag>.txt: alvo, clipe e velocidade em cada foto, quantas tentativas foram recusadas e o RESULTADO.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { const string ARG = "Ic_correr correr Empinador_Lívia 2";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p04_npcs/", PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/";
  const float DIST = 4f, ALTURA = 0.9f;
  static readonly FieldInfo fReal = typeof(PipaVerse.Personagem).GetField("nomeReal", BindingFlags.NonPublic | BindingFlags.Instance);
  static PipaVerse.Personagem alvo; static Transform quadril, peE, peD, cabeca; static Vector3 lado; static string tag, id, rel; static int n, recusadas; static double prox, fim;
  static Vector3 posAnt; static float tAnt, vel, vmax; static bool queriaCorrer; static Transform jogT;
  static string Real(PipaVerse.Personagem p) { try { return fReal.GetValue(p) as string ?? "-"; } catch { return "?"; } }
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var a = ARG.Split(' '); if (a.Length < 3) return "uso: <tag> <andar|correr> <nome>"; tag = a[0]; queriaCorrer = a[1] == "correr"; string filtro = string.Join(" ", a.Skip(2));
    var j = PipaVerse.Jogador.Atual; if (j == null || Camera.main == null) return "sem Jogador/câmera";
    alvo = null; float melhor = 80f * 80f;
    foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)) {
      if (p == null || p == j.personagem || p.Animator == null || !p.Animator.isHuman || !p.name.Contains(filtro)) continue;
      float d = (p.transform.position - j.transform.position).sqrMagnitude; if (d < melhor) { melhor = d; alvo = p; } }
    if (alvo == null) return "não achei \"" + filtro + "\" a até 80 m";
    var an = alvo.Animator; quadril = an.GetBoneTransform(HumanBodyBones.Hips); peE = an.GetBoneTransform(HumanBodyBones.LeftFoot); peD = an.GetBoneTransform(HumanBodyBones.RightFoot); cabeca = an.GetBoneTransform(HumanBodyBones.Head);
    if (quadril == null || peE == null || peD == null || cabeca == null) return "o avatar de " + alvo.name + " não tem quadril/pés/cabeça";
    lado = Vector3.Cross(Vector3.up, alvo.transform.forward); lado.y = 0f; lado.Normalize(); jogT = j.transform;
    { var dj = jogT.position - alvo.transform.position; dj.y = 0f; if (Vector3.Dot(lado, dj) > 0f) lado = -lado; }   // lado oposto ao jogador
    System.IO.File.Delete(PASTA + "jb_seq_" + tag + ".txt");
    n = 0; recusadas = 0; vmax = 0f; prox = EditorApplication.timeSinceStartup + 0.3; fim = EditorApplication.timeSinceStartup + 14.0; posAnt = alvo.transform.position; tAnt = Time.time; vel = 0f;
    rel = $"alvo {alvo.name}; clipe real {Real(alvo)}; a {Mathf.Sqrt(melhor):F1} m do jogador; câmera presa ao NPC, de lado, a {DIST:F0} m, do lado oposto ao jogador\n";
    id = System.Guid.NewGuid().ToString(); SessionState.SetString("jbh_fotos", id);
    Application.onBeforeRender -= Cam; Application.onBeforeRender += Cam; EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return "jbh_fotos " + tag + ": " + rel.Trim();
  }
  static Vector3 Centro() { var p = alvo.transform.position; return new Vector3(p.x, p.y + ALTURA, p.z); }
  static void Cam() { var c = Camera.main; if (c == null || alvo == null) return; var o = Centro(); var p = o + lado * DIST; c.transform.SetPositionAndRotation(p, Quaternion.LookRotation(o - p, Vector3.up)); }
  static bool Dentro(Camera c, Vector3 w) { var v = c.WorldToViewportPoint(w); return v.z > 0.3f && v.x > 0.03f && v.x < 0.97f && v.y > 0.03f && v.y < 0.97f; }
  static bool Tapado() { var o = Centro(); var c = o + lado * DIST;
    if (jogT != null) { var pj = jogT.position + Vector3.up * ALTURA; var seg = o - c; float u = Mathf.Clamp01(Vector3.Dot(pj - c, seg) / seg.sqrMagnitude); if ((c + seg * u - pj).magnitude < 1.2f) return true; }   // o jogador na frente
    return Physics.Linecast(c, o, out var h) && !h.collider.transform.IsChildOf(alvo.transform.root); }
  static void Fim() { Application.onBeforeRender -= Cam; EditorApplication.update -= Tick;
    float lim = queriaCorrer ? 2f : 0.3f; string mov = vmax >= lim ? (queriaCorrer ? "CORREU" : "ANDOU") : (queriaCorrer ? "NÃO CORREU (< 2 m/s)" : "NÃO ANDOU (< 0,3 m/s)");
    rel += $"RESULTADO: {n} fotos com o NPC inteiro no quadro (quadril, pés e cabeça); {recusadas} tentativas recusadas; velocidade máxima {vmax:F2} m/s — {mov}" + (n >= 8 && vmax >= lim ? " — SERVE" : " — NÃO SERVE") + "\n";
    System.IO.File.WriteAllText(PASTA + "jb_seq_" + tag + ".txt", rel); }
  static void Tick() {
    if (SessionState.GetString("jbh_fotos", "") != id || !EditorApplication.isPlaying || alvo == null) { Fim(); return; }
    double agora = EditorApplication.timeSinceStartup; if (agora > fim) { Fim(); return; }
    if (agora < prox) return; prox = agora + 0.25;
    var q = alvo.transform; float dtj = Time.time - tAnt; if (dtj > 1e-4f) { var d = q.position - posAnt; d.y = 0f; vel = d.magnitude / dtj; if (vel > vmax && vel < 15f) vmax = vel; } posAnt = q.position; tAnt = Time.time;
    if (Tapado()) { lado = -lado; if (Tapado()) { lado = -lado; recusadas++; return; } }   // obstáculo: troca de lado; dos dois lados, recusa
    var c = Camera.main; if (c == null) { recusadas++; return; }
    Cam();   // a conferência é feita com a câmera JÁ no ponto da foto
    bool ok = Dentro(c, quadril.position) && Dentro(c, peE.position) && Dentro(c, peD.position) && Dentro(c, cabeca.position);
    if (!ok) { recusadas++; return; }
    n++; System.IO.Directory.CreateDirectory(FOTOS); ScreenCapture.CaptureScreenshot(FOTOS + "jb_seq_" + tag + "_" + n + ".png");
    rel += $"foto {n}: NPC inteiro no quadro; clipe real {Real(alvo)}; velocidade {vel:F2} m/s\n";
    if (n >= 8) Fim();
  }
}
