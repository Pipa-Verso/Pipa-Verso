// 26/11/2026 (ANDAR_NPCS): sequência de 8 fotos com a câmera PARADA NO MUNDO, de lado, de um NPC andando ou correndo.
// E1c_correr correr Empinador_Caio = "<tag> <andar|correr>" — escolhe o NPC humano mais perto do jogador (até 40 m) cujo clipe REAL é andar/andar_jogador ou correr e que
// está se deslocando (> 0,3 m/s para andar, > 2 m/s para correr). A câmera do jogo é posta a 3,5 m de lado dele, 0,9 m de altura, e fica nesse
// ponto do mundo (Application.onBeforeRender, depois do CameraRig; nenhuma câmera nova, nenhum RenderTexture); 8 fotos a cada 0,25 s em
// production/qa/evidence/pedidos_2026-11-23/p04_npcs/jb_seq_<tag>_<n>.png; depois a câmera volta ao CameraRig sozinha. Esconder o HUD antes (p04_hud).
// Grava medidas/jb_seq_<tag>.txt: quem foi fotografado, clipe, velocidade e se o quadril estava no quadro em cada foto.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { const string ARG = "E1c_correr correr Empinador_Caio";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p04_npcs/", PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/";
  static readonly FieldInfo fReal = typeof(PipaVerse.Personagem).GetField("nomeReal", BindingFlags.NonPublic | BindingFlags.Instance);
  static PipaVerse.Personagem alvo; static Vector3 camPos; static Quaternion camRot; static string tag, id, rel; static int n; static double prox; static Vector3 posAnt; static float vel, vmax; static bool queriaCorrer;
  static string Real(PipaVerse.Personagem p) { try { return fReal.GetValue(p) as string ?? "-"; } catch { return "?"; } }
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var a = ARG.Split(' '); tag = a[0]; bool correr = a.Length > 1 && a[1] == "correr"; string filtro = a.Length > 2 ? string.Join(" ", a.Skip(2)) : "";
    var j = PipaVerse.Jogador.Atual; var cam = Camera.main; if (j == null || cam == null) return "sem Jogador/câmera";
    alvo = null; float melhor = (filtro != "" ? 80f : 40f) * (filtro != "" ? 80f : 40f);
    foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)) {
      if (p == null || p == j.personagem || p.Animator == null || !p.Animator.isHuman || (filtro != "" && !p.name.Contains(filtro))) continue; var r = Real(p);
      if (filtro == "" && (correr ? r != "correr" : !(r == "andar" || r == "andar_jogador"))) continue;   // com nome: é ESSE NPC, esteja no clipe que estiver
      float d = (p.transform.position - j.transform.position).sqrMagnitude; if (d < melhor) { melhor = d; alvo = p; } }
    if (alvo == null) return filtro != "" ? "não achei \"" + filtro + "\" a até 80 m" : "ninguém " + (correr ? "correndo" : "andando") + " a até 40 m";
    var q = alvo.transform; var lado = Vector3.Cross(Vector3.up, q.forward).normalized; var olhar = q.position + Vector3.up * 0.8f + q.forward * 0.6f;
    camPos = olhar + lado * 3.5f + Vector3.up * 0.1f;
    // sem obstáculo entre a câmera e o quadril: se houver, tenta o outro lado
    if (Physics.Linecast(camPos, olhar, out var h) && !h.collider.transform.IsChildOf(q.root)) { camPos = olhar - lado * 3.5f + Vector3.up * 0.1f; }
    camRot = Quaternion.LookRotation(olhar - camPos, Vector3.up);
    n = 0; vmax = 0f; queriaCorrer = correr; prox = EditorApplication.timeSinceStartup + 0.3; posAnt = q.position; vel = 0f; rel = $"alvo {alvo.name}; clipe real {Real(alvo)}; a {Mathf.Sqrt(melhor):F1} m do jogador; câmera parada em {camPos:F1}\n";
    id = System.Guid.NewGuid().ToString(); SessionState.SetString("jb_fotos", id);
    Application.onBeforeRender -= Cam; Application.onBeforeRender += Cam; EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return "jb_fotos " + tag + ": " + rel.Trim();
  }
  static void Cam() { var c = Camera.main; if (c != null) c.transform.SetPositionAndRotation(camPos, camRot); }
  static void Fim() { Application.onBeforeRender -= Cam; EditorApplication.update -= Tick;
    float lim = queriaCorrer ? 2f : 0.3f; rel += $"RESULTADO: {n} fotos; velocidade máxima {vmax:F2} m/s — " + (vmax >= lim ? (queriaCorrer ? "CORREU" : "ANDOU") : (queriaCorrer ? "NÃO CORREU (< 2 m/s): a sequência não serve" : "NÃO ANDOU (< 0,3 m/s): a sequência não serve")) + "\n";
    System.IO.File.WriteAllText(PASTA + "jb_seq_" + tag + ".txt", rel); }
  static void Tick() {
    if (SessionState.GetString("jb_fotos", "") != id || !EditorApplication.isPlaying || alvo == null) { Fim(); return; }
    if (EditorApplication.timeSinceStartup < prox) return;
    var q = alvo.transform; vel = (q.position - posAnt).magnitude / 0.25f; posAnt = q.position; if (n >= 1 && vel > vmax) vmax = vel;
    var c = Camera.main; var v = c != null ? c.WorldToViewportPoint(q.position + Vector3.up * 0.8f) : Vector3.zero;
    bool dentro = v.z > 0f && v.x > 0.03f && v.x < 0.97f && v.y > 0.03f && v.y < 0.97f;
    n++; System.IO.Directory.CreateDirectory(FOTOS); ScreenCapture.CaptureScreenshot(FOTOS + "jb_seq_" + tag + "_" + n + ".png");
    rel += $"foto {n}: quadril no quadro={dentro}; clipe real {Real(alvo)}; velocidade {(n == 1 ? 0f : vel):F2} m/s\n";
    prox = EditorApplication.timeSinceStartup + 0.25;
    if (n >= 8) Fim();
  }
}
