// 29/10/2026 T32 — "a perna faz uma volta por detrás e um 360 por cima da cabeça no fim da subida do muro".
// Teste NO PLAY, só leitura + reflexão (nada gravado no projeto). ARG:
//   rodada <rotulo>;<semContatos 0|1>   — acha 3 obstáculos perto (muro ~1 m, parede ~1,9 m, laje ~2,7 m), sobe cada um pelo
//                                         TentarEscalar do jogo, grava TODOS os quadros (ossos das pernas no fim do quadro)
//                                         e 12 prints do fim da subida (câmera de lado). Saída em T32_escalar/<rotulo>_*.
//   resultado                           — devolve o resumo da última rodada
using UnityEngine; using System.Reflection; using System.Linq; using System.Collections; using System.Collections.Generic; using System.Text;
public static class Script {
  const string ARG = "@ARG@";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/APROVACAO_29-10/T32_escalar/";
  static Camera camJogo; static Camera CAM() => camJogo != null ? camJogo : Camera.main;
  static Vector3 camPos; static Vector3 camAlvo; static bool camFixa; static float angCam; static Bounds[] rends;
  static readonly System.Globalization.CultureInfo IC = System.Globalization.CultureInfo.InvariantCulture;
  static object G(object o, string n) { if (o == null) return null; var t = o.GetType(); while (t != null) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); var p = t.GetProperty(n, F); if (p != null) return p.GetValue(o); t = t.BaseType; } return null; }
  static void S(object o, string n, object v) { var t = o.GetType(); while (t != null) { var f = t.GetField(n, F); if (f != null) { f.SetValue(o, v); return; } t = t.BaseType; } }
  static PipaVerse.Jogo J => Object.FindFirstObjectByType<PipaVerse.Jogo>();
  static string F3(Vector3 v) => string.Format(IC, "{0:F4},{1:F4},{2:F4}", v.x, v.y, v.z);
  static string Q4(Quaternion q) => string.Format(IC, "{0:F5},{1:F5},{2:F5},{3:F5}", q.x, q.y, q.z, q.w);

  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var a = ARG.Split(new[] { ' ' }, 2); string cmd = a[0], resto = a.Length > 1 ? a[1] : "";
    if (cmd == "resultado") return System.IO.File.Exists(DIR + "ultimo.txt") ? System.IO.File.ReadAllText(DIR + "ultimo.txt").Replace("\"", "'").Replace("\n", " | ") : "sem resultado";
    if (cmd != "rodada") return "comando?";
    var ps = resto.Split(';'); string rot = ps[0].Trim(); bool semContatos = ps.Length > 1 && ps[1].Trim() == "1";
    var jg = J; var jog = (PipaVerse.Jogador)G(jg, "jogador");
    System.IO.File.WriteAllText(DIR + "ultimo.txt", "rodando " + rot);
    jog.StartCoroutine(Rodada(jg, jog, rot, semContatos));
    return "rodada " + rot + " iniciada (semContatos=" + semContatos + ")";
  }

  static readonly float[] QL = { 70, 76, 79, 81, 82, 83, 84, 85, 86, 88, 95, 110 };
  struct Cand { public Vector3 pes, dir; public float h; public string nome; }

  static List<Cand> Achar(Vector3 centro, float hMin, float hMax, float raio)
  {
    // grade de pontos no chão; em cada um, 8 direções: parede a até 0,55 m (normal horizontal), topo livre acima
    var m = PipaVerse.Tri.MascaraCenario; var r = new List<Cand>();
    for (float x = -raio; x <= raio && r.Count < 200; x += 1.3f)
    for (float z = -raio; z <= raio && r.Count < 200; z += 1.3f)
    {
      var p0 = centro + new Vector3(x, 0, z);
      if (!Physics.Raycast(new Vector3(p0.x, centro.y + 30f, p0.z), Vector3.down, out var hc, 60f, m, QueryTriggerInteraction.Ignore)) continue;
      if (Vector3.Angle(hc.normal, Vector3.up) > 4f) continue;
      var pes = hc.point;
      if (Physics.CheckCapsule(pes + Vector3.up * 0.35f, pes + Vector3.up * 1.6f, 0.3f, m, QueryTriggerInteraction.Ignore)) continue;
      for (int k = 0; k < 8; k++)
      {
        var d = Quaternion.Euler(0, k * 45f, 0) * Vector3.forward;
        if (!Physics.Raycast(pes + Vector3.up * 0.5f, d, out var w, 0.6f, m, QueryTriggerInteraction.Ignore)) continue;
        if (w.collider.attachedRigidbody != null || w.collider.transform.root.name.Contains("Trafego")) continue;
        { var nm = w.collider.name; if (!(nm.StartsWith("Box") || nm.StartsWith("Casa") || nm.Contains("Muro") || nm.Contains("muro") || nm.Contains("Parede") || nm.Contains("Laje") || nm.Contains("Mureta"))) continue; }
        var n = new Vector3(w.normal.x, 0, w.normal.z); if (n.magnitude < 0.95f) continue; n.Normalize();
        var dentro = -n;
        if (!Physics.Raycast(new Vector3(w.point.x, pes.y + hMax + 0.6f, w.point.z) + dentro * 0.35f, Vector3.down, out var tp, hMax + 0.6f, m, QueryTriggerInteraction.Ignore)) continue;
        float h = tp.point.y - pes.y; if (h < hMin || h > hMax) continue;
        if (Vector3.Angle(tp.normal, Vector3.up) > 6f) continue;
        var pp = w.point - dentro * 0.4f; pp.y = pes.y;
        r.Add(new Cand { pes = pp, dir = dentro, h = h, nome = w.collider.name + "@" + pp.ToString("F1") });
        break;
      }
    }
    return r.OrderBy(x => (x.pes - centro).sqrMagnitude).ToList();
  }

  static IEnumerator Rodada(PipaVerse.Jogo jg, PipaVerse.Jogador jog, string rot, bool semContatos)
  {
    var res = new StringBuilder();
    var inicio = jog.Posicao;
    var faixas = new (string nome, float a, float b)[] { ("muro", 0.80f, 1.30f), ("parede", 1.55f, 2.25f), ("laje", 2.50f, 3.15f) };
    var tentar = typeof(PipaVerse.Jogador).GetMethod("TentarEscalar", F);
    var rig = G(jg, "rig"); camJogo = G(rig, "camera") as Camera; var hud = G(jg, "hud") as PipaVerse.UI.HudUI ?? Object.FindFirstObjectByType<PipaVerse.UI.HudUI>();
    if (hud != null) hud.EsconderInicio = true; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    var el = jog.GetComponent<PipaVerse.EscaladaLaje>();
    Behaviour contatos = null;
    foreach (var fx in faixas)
    {
      var cands = Achar(inicio, fx.a, fx.b, 140f);
      // prefere lugares abertos: quantas posições de câmera de lado (3,8 m, +1,3 m) ficam livres em volta do corpo no começo e no topo
      {
        var mm = ~(1 << jog.gameObject.layer) & ~(1 << 2);
        int Aberto(Cand c) {
          int k = 0; var l0 = Vector3.Cross(Vector3.up, c.dir).normalized;
          foreach (var alt in new[] { 1.0f, c.h + 1.0f })
          foreach (var a in new[] { 0f, 180f, 20f, -20f, 160f, 200f }) {
            var alvo = c.pes + c.dir * (alt > 1.5f ? 0.6f : 0f) + Vector3.up * alt; var pc = alvo + (Quaternion.Euler(0, a, 0) * l0) * 3.8f + Vector3.up * 1.3f;
            if (!Physics.CheckSphere(pc, 0.4f, mm, QueryTriggerInteraction.Ignore) && !Physics.Linecast(pc, alvo, mm, QueryTriggerInteraction.Ignore)) k++;
          }
          return k;
        }
        cands = cands.Take(80).OrderByDescending(c => Aberto(c)).ToList();
      }
      res.AppendLine($"{fx.nome}: {cands.Count} candidatos");
      bool feito = false;
      for (int passe = 0; passe < 2 && !feito; passe++)
      foreach (var cd in cands.Take(200))
      {
        jog.Teleportar(cd.pes + Vector3.up * 0.02f); jog.Virar(PipaVerse.Tri.YawDe(cd.dir));
        for (int i = 0; i < 6; i++) yield return null;
        var an = jog.personagem != null ? jog.personagem.Animator : null;
        if (an == null) { res.AppendLine("sem animator"); break; }
        if (contatos == null) contatos = an.GetComponent<PipaVerse.Avatares.ContatosJogadorGenies>() ?? an.GetComponentInParent<PipaVerse.Avatares.ContatosJogadorGenies>();
        if (contatos != null) contatos.enabled = !semContatos;
        // câmera: de lado, fixa, fora de qualquer parede, enquadrando do pé no chão até a cabeça em cima
        {
          var cam = CAM(); float meia = cam.fieldOfView * 0.5f * Mathf.Deg2Rad;
          var baixo = cd.pes + cd.dir * 0.2f; var cima = cd.pes + cd.dir * 0.9f + Vector3.up * (cd.h + 1.9f);
          camAlvo = (baixo + cima) * 0.5f; float span = (cima - baixo).magnitude * 0.62f + 0.4f;
          float D = span / Mathf.Tan(meia) + 0.3f; var lado0 = Vector3.Cross(Vector3.up, cd.dir).normalized; camFixa = false;
          foreach (var ang in new[] { 0f, 180f, 20f, -20f, 160f, 200f, 40f, -40f, 140f, 220f, 60f, -60f, 120f, 240f })
          foreach (var dd in new[] { D, D * 1.25f, D * 1.5f, D * 0.8f })
          foreach (var up_ in new[] { 0.4f, 1.2f, 2.2f, 3.4f })
          {
            var ladoC = Quaternion.Euler(0, ang, 0) * lado0; var pc = camAlvo + ladoC * dd + Vector3.up * up_;
            var m = PipaVerse.Tri.MascaraCenario;
            bool livre = !Physics.CheckSphere(pc, 0.3f, m, QueryTriggerInteraction.Ignore)
              && !Physics.Linecast(pc, camAlvo, m, QueryTriggerInteraction.Ignore)
              && !Physics.Linecast(pc, cima, m, QueryTriggerInteraction.Ignore) && !Physics.Linecast(pc, cd.pes + Vector3.up * 1.2f, m, QueryTriggerInteraction.Ignore);
            if (livre) { camPos = pc; camFixa = true; goto achou; }
          }
          achou:
          if (!camFixa && passe == 0) continue;
          if (camFixa) res.AppendLine($"  câmera em {camPos:F1} (dist {(camPos - camAlvo).magnitude:F1} m)");
        }
        camPos = Vector3.zero; angCam = 0f; rends = null;
        float tAntes = Time.timeScale; Time.timeScale = 0.25f;
        bool ok = (bool)tentar.Invoke(jog, null);
        if (!ok) { Time.timeScale = tAntes; continue; }
        var esc = G(jog, "escalada"); var meta = G(esc, "meta");
        string tipo = el != null && el.Ativo ? "laje(pose_escalar_laje)" : meta != null ? (string)G(meta, "clipe") : esc != null ? "calculada/" + (string)G(esc, "fase") : "?";
        float dur = el != null && el.Ativo ? (PipaVerse.PoseCalculadaGenies.Quadros("pose_escalar_laje") - 1) / 30f : meta != null ? (float)G(meta, "Duracao") : 2f;
        string esperado = fx.nome == "muro" ? "travessia_085" : fx.nome == "parede" ? "travessia_200" : "laje";
        if (!tipo.StartsWith(esperado))
        {
          while ((el != null && el.Ativo) || G(jog, "escalada") != null) yield return null;
          Time.timeScale = tAntes; for (int i = 0; i < 5; i++) yield return null; continue;
        }
        res.AppendLine($"  {fx.nome} em {cd.nome} h={cd.h:F2} tipo={tipo} dur={dur:F2}s pes={cd.pes:F2}");
        var csv = new StringBuilder("t,quadro,estado,anim,poseAtiva,posePeso,poseClipe,poseQuadro," +
          "raiz_pos,raiz_rot,hips_pos,hips_rot,LUL_pos,LUL_rot,LLL_pos,LLL_rot,LF_pos,LF_rot,LT_pos,RUL_pos,RUL_rot,RLL_pos,RLL_rot,RF_pos,RF_rot,RT_pos\n");
        var ossos = new[] { HumanBodyBones.Hips, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes,
                            HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightToes };
        var T = ossos.Select(o => an.GetBoneTransform(o)).ToArray();
        var lado = Vector3.Cross(Vector3.up, cd.dir).normalized;   // direita do jogador
        float t0 = Time.time; int foto = 0; float tFim = -1f; int nq = 0;
        var wait = new WaitForEndOfFrame();
        while (true)
        {
          yield return null;                                         // depois do Update (a câmera do jogo já andou)
          {
            // câmera que acompanha o corpo, de lado, sempre com o quadril, a cabeça e os pés à vista (nada entre)
            var hips = an.GetBoneTransform(HumanBodyBones.Hips).position; var cab = an.GetBoneTransform(HumanBodyBones.Head).position;
            var peL = an.GetBoneTransform(HumanBodyBones.LeftFoot).position; var m = ~(1 << jog.gameObject.layer) & ~(1 << 2);
            var lado0 = Vector3.Cross(Vector3.up, cd.dir).normalized;
            System.Func<float, Vector3> P = a => hips + (Quaternion.Euler(0, a, 0) * lado0) * 3.8f + Vector3.up * 1.3f;
            if (rends == null) { var c0 = hips; rends = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.enabled && (r.bounds.center - c0).magnitude < 25f && r.bounds.size.magnitude < 80f && !r.transform.IsChildOf(jog.transform)).Select(r => r.bounds).ToArray(); }
            System.Func<Vector3, bool> Livre = pc => !rends.Any(b => { var bb = b; bb.Expand(0.3f); return bb.Contains(pc); }) && !Physics.CheckSphere(pc, 0.25f, m, QueryTriggerInteraction.Ignore)
              && !Physics.Linecast(pc, hips, m, QueryTriggerInteraction.Ignore) && !Physics.Linecast(pc, cab, m, QueryTriggerInteraction.Ignore) && !Physics.Linecast(pc, peL, m, QueryTriggerInteraction.Ignore)
              && !Physics.Linecast(hips, pc, m, QueryTriggerInteraction.Ignore) && !Physics.Linecast(cab, pc, m, QueryTriggerInteraction.Ignore) && !Physics.Linecast(peL, pc, m, QueryTriggerInteraction.Ignore);   // os dois sentidos: parede de malha só bate pela frente
            bool bf = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;     // dentro de casa de malha: a saída pela parede também conta
            System.Func<Vector3, bool> LivreBF = pc => Livre(pc) && !Physics.CheckSphere(pc, 0.6f, m, QueryTriggerInteraction.Ignore);
            if (!camFixa || !LivreBF(P(angCam)))
              foreach (var a in new[] { 0f, 180f, 20f, -20f, 160f, 200f, 40f, -40f, 140f, 220f, 60f, -60f, 120f, 240f })
                if (LivreBF(P(a))) { angCam = a; camFixa = true; break; }
            Physics.queriesHitBackfaces = bf;
            var alvoPos = P(angCam); camPos = alvoPos;
            var ct = CAM().transform; ct.position = camPos; ct.rotation = Quaternion.LookRotation((hips + cab) * 0.5f - camPos, Vector3.up);
          }
          if (hud != null) hud.EsconderInicio = true;
          yield return wait;
          float t = Time.time - t0; nq++;
          bool ativo = (el != null && el.Ativo) || G(jog, "escalada") != null;
          if (!ativo && tFim < 0f) tFim = t;
          // câmera de lado (olha do lado esquerdo do jogador para a direita), corpo inteiro

          var r0 = jog.transform;
          var e2 = G(jog, "escalada");
          string estado = el != null && el.Ativo ? "laje" : e2 != null ? (string)G(e2, "fase") : "livre";
          csv.Append(string.Format(IC, "{0:F4},{1},{2},{3},{4},{5:F3},{6},{7:F2},", t, nq, estado, jog.personagem.Animacao, jog.PoseAtiva, jog.PosePeso, jog.PoseClipe, jog.PoseQuadro));
          csv.Append("\"" + F3(r0.position) + "\",\"" + Q4(r0.rotation) + "\",\"" + F3(T[0].position) + "\",\"" + Q4(T[0].rotation) + "\",");
          csv.Append("\"" + F3(T[1].position) + "\",\"" + Q4(T[1].rotation) + "\",\"" + F3(T[2].position) + "\",\"" + Q4(T[2].rotation) + "\",\"" + F3(T[3].position) + "\",\"" + Q4(T[3].rotation) + "\",\"" + F3(T[4] != null ? T[4].position : T[3].position) + "\",");
          csv.Append("\"" + F3(T[5].position) + "\",\"" + Q4(T[5].rotation) + "\",\"" + F3(T[6].position) + "\",\"" + Q4(T[6].rotation) + "\",\"" + F3(T[7].position) + "\",\"" + Q4(T[7].rotation) + "\",\"" + F3(T[8] != null ? T[8].position : T[7].position) + "\"\n");
          // 12 prints do fim da subida: de 50 % da duração até 0,35 s depois de terminar
          float ini = dur * 0.5f, fim = dur + 0.35f;
          float alvoF = tipo.StartsWith("laje") ? QL[Mathf.Min(foto, 11)] / 30f : ini + (fim - ini) * foto / 11f;
          if (foto < 12 && t >= alvoF)
          {
            ScreenCapture.CaptureScreenshot(DIR + $"{rot}_{fx.nome}_{foto:00}.png");
            { var ct_ = CAM().transform; csv.Append($"#foto {foto} t={t:F3} cam={ct_.position.x:F3};{ct_.position.y:F3};{ct_.position.z:F3} frente={ct_.forward.x:F3};{ct_.forward.y:F3};{ct_.forward.z:F3} quadril={an.GetBoneTransform(HumanBodyBones.Hips).position.x:F2};{an.GetBoneTransform(HumanBodyBones.Hips).position.y:F2};{an.GetBoneTransform(HumanBodyBones.Hips).position.z:F2} ang={angCam:F0} livre={camFixa}\n"); }
            foto++;
          }
          if (tFim >= 0f && t > tFim + 0.6f && foto >= 12) break;
          if (t > dur + 6f) break;
        }
        Time.timeScale = tAntes;
        System.IO.File.WriteAllText(DIR + $"{rot}_{fx.nome}.csv", csv.ToString());
        res.AppendLine($"  fim em t={tFim:F2}s quadros={nq} pos={jog.Posicao:F2}");
        feito = true;
        for (int i = 0; i < 10; i++) yield return null;
        break;
      }
      if (!feito) res.AppendLine($"  {fx.nome}: nenhum subiu");
    }
    if (contatos != null) contatos.enabled = true;
    if (hud != null) hud.EsconderInicio = false;
    jog.Teleportar(inicio + Vector3.up * 0.02f);
    res.AppendLine("FIM");
    System.IO.File.WriteAllText(DIR + "ultimo.txt", res.ToString());
  }
}
