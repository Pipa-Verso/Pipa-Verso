// 12/11/2026 (t03, ré/arrancada/freio da bike). Só em Play. ARG:
//  "prep"                      — tira da bike, acha em volta do jogador a direção com mais rua livre (sem parede, com chão),
//                                estaciona a BMX livre mais perto ali virada para essa direção e monta.
//  "teste rot|dur|Tecla:t0-t1,...|fotos t,t|modo" — TECLAS REAIS (Input System, mesmo método do a9_zb) numa linha do tempo e
//                                REGISTRO QUADRO A QUADRO: t, dt, teclas, v interna, velocidade medida (deslocamento/dt ao longo
//                                da bike), θ do pedivela, em pé/sprint, distância de cada pé ao pedal mais perto (cm).
//                                modo "antes" = números de antes (3 m/s², ré 1,5 m/s, freio 6 m/s²) postos no AjustesBike
//                                por reflexão; "depois" = os padrões novos do AjustesBike.
//                                log em tools/agentes_12-11/t03_re_bike/log_<rot>.txt, fotos em fotos/t03_<rot>_<n>.png
//  "ler rot"                   — devolve o log.
using UnityEngine; using UnityEditor; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using System.Reflection; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t03_re_bike/";
  static string rot; static float dur, t0, tAnt; static Vector3 pAnt; static List<(Key k, float a, float b)> janelas; static List<float> fotos; static int nFoto;
  static System.Text.StringBuilder log = new System.Text.StringBuilder(); static PipaVerse.Jogador jog; static PipaVerse.Pedalar ped; static Animator an;
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  static void S(object o, string n, float x) { var f = o.GetType().GetField(n, F); if (f != null) f.SetValue(o, x); }
  public static string Run() {
    if (ARG.StartsWith("ler ")) { var a = D + "log_" + ARG.Substring(4) + ".txt"; return System.IO.File.Exists(a) ? System.IO.File.ReadAllText(a) : "sem log"; }
    if (!Application.isPlaying) return "fora do Play";
    jog = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (jog == null) return "sem jogador"; ped = jog.GetComponent<PipaVerse.Pedalar>();
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    if (ARG == "prep") {
      if (ped.Ativo) ped.Desmontar();
      var p0 = jog.transform.position; float melhor = -1f; Vector3 dirM = Vector3.forward;
      for (int i = 0; i < 36; i++) {
        float g = i * 10f * Mathf.Deg2Rad; var dir = new Vector3(Mathf.Sin(g), 0, Mathf.Cos(g)); float livre = 0f;
        float lim = Physics.SphereCast(p0 + Vector3.up * 0.8f, 0.5f, dir, out var h, 80f, ~0, QueryTriggerInteraction.Ignore) ? h.distance : 80f;
        for (float s = 1f; s <= lim; s += 1f) {
          var q = p0 + dir * s;
          if (!Physics.Raycast(q + Vector3.up * 1.5f, Vector3.down, out var hc, 3f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(hc.point.y - p0.y) > 0.3f) break;
          var nv = PipaVerse.AguaMundo.Nivel(q); if (nv.HasValue && nv.Value > hc.point.y) break;
          livre = s;
        }
        if (livre > melhor) { melhor = livre; dirM = dir; }
      }
      var b = PipaVerse.Bicicleta.Todos.Where(x => x != null && !x.Montada).OrderBy(x => (x.transform.position - p0).sqrMagnitude).FirstOrDefault(); if (b == null) return "sem bike";
      b.Estacionar(p0, PipaVerse.Tri.YawDe(dirM)); Physics.SyncTransforms();
      var lado = Vector3.Cross(Vector3.up, dirM); jog.Teleportar(p0 - lado * 0.6f); Physics.SyncTransforms();
      bool ok = ped.AlternarMontar(true);
      return $"montar={ok} bike={b.name} em {p0:F2} dir={dirM:F2} livre={melhor:F0}m";
    }
    if (!ARG.StartsWith("teste ")) return $"ativo={ped.Ativo} anim={ped.Animando} v={(float)G(ped, "v"):F2} pos={jog.transform.position:F2}";
    var p = ARG.Substring(6).Split('|');
    rot = p[0]; dur = float.Parse(p[1], ci); janelas = new List<(Key, float, float)>();
    foreach (var w in p[2].Split(',')) { if (w.Trim() == "") continue; var kv = w.Split(':'); var ab = kv[1].Split('-'); janelas.Add(((Key)System.Enum.Parse(typeof(Key), kv[0]), float.Parse(ab[0], ci), float.Parse(ab[1], ci))); }
    fotos = p.Length > 3 && p[3].Trim() != "" ? p[3].Split(',').Select(x => float.Parse(x, ci)).ToList() : new List<float>(); nFoto = 0;
    string modo = p.Length > 4 ? p[4] : "depois";
    var aj = G(ped, "aj"); var novo = new PipaVerse.AjustesBike();
    if (modo == "antes") { S(aj, "aceleraArrancada", 3f); S(aj, "aceleraAlta", 3f); S(aj, "velRe", 1.5f); S(aj, "aceleraRe", 6f); S(aj, "freia", 6f); }
    else foreach (var n in new[] { "aceleraArrancada", "aceleraAlta", "velRe", "aceleraRe", "freia" }) S(aj, n, (float)G(novo, n));
    var av = Object.FindFirstObjectByType<PipaVerse.Avatares.AvatarJogador>(); an = av != null ? av.AnimatorVisivel : null;
    Application.runInBackground = true;
    log.Clear();
    log.AppendLine($"# {rot} modo={modo} montado={ped.Ativo} acelera={G(aj, "aceleraArrancada")}/{G(aj, "aceleraAlta")} re={G(aj, "velRe")}@{G(aj, "aceleraRe")} freia={G(aj, "freia")} solta={ped.solta}");
    log.AppendLine("t\tdt\tteclas\tv\tv_medida\ttheta\temPe\tsprint\tpeE_cm\tpeD_cm\tx\tz");
    t0 = Time.time; tAnt = -1f; pAnt = jog.transform.position;
    InputSystem.onBeforeUpdate -= B; InputSystem.onBeforeUpdate += B; EditorApplication.update -= Q; EditorApplication.update += Q;
    return "rodando " + rot;
  }
  static Key[] Ativas(float t) => janelas.Where(w => t >= w.a && t < w.b).Select(w => w.k).Distinct().ToArray();
  static void B() {
    var kb = Keyboard.current; if (kb == null) return; float t = Time.time - t0;
    if (!Application.isPlaying || t >= dur) { InputSystem.onBeforeUpdate -= B; InputState.Change(kb, new KeyboardState(), InputUpdateType.Dynamic); return; }
    if (InputState.currentUpdateType == InputUpdateType.Dynamic) InputState.Change(kb, new KeyboardState(Ativas(t)), InputUpdateType.Dynamic);
  }
  static float Pe(HumanBodyBones b) {
    if (an == null || ped.Bike == null) return -1f; var m = an.GetBoneTransform(b); if (m == null) return -1f; float best = 999f;
    foreach (Transform c in ped.Bike.transform) { if (!c.name.StartsWith("Pedal")) continue; var r = c.GetComponent<Renderer>(); var x = r != null ? r.bounds.center : c.position; best = Mathf.Min(best, Vector3.Distance(m.position, x)); }
    return best * 100f;
  }
  static int ultQ = -1;
  static void Q() {
    float t = Time.time - t0;
    if (!Application.isPlaying || t >= dur + 0.3f) { EditorApplication.update -= Q; System.IO.File.WriteAllText(D + "log_" + rot + ".txt", log.ToString()); return; }
    if (Time.frameCount == ultQ) return; ultQ = Time.frameCount;
    var pos = jog.transform.position; float dt = tAnt < 0f ? 0f : t - tAnt; var d = pos - pAnt; d.y = 0f; tAnt = t; pAnt = pos;
    float yaw = (float)G(ped, "yaw"); float vm = dt > 1e-4f ? Vector3.Dot(d, PipaVerse.Tri.Frente(yaw)) / dt : 0f;
    var ks = string.Join("", Ativas(t).Select(k => k.ToString()));
    log.AppendLine($"{t:F3}\t{dt:F3}\t{ks}\t{(float)G(ped, "v"):F2}\t{vm:F2}\t{(float)G(ped, "theta"):F2}\t{(float)G(ped, "emPe"):F2}\t{(float)G(ped, "sprint"):F2}\t{Pe(HumanBodyBones.LeftFoot):F1}\t{Pe(HumanBodyBones.RightFoot):F1}\t{pos.x:F2}\t{pos.z:F2}");
    if (nFoto < fotos.Count && t >= fotos[nFoto]) { nFoto++; ScreenCapture.CaptureScreenshot(D + "fotos/t03_" + rot + "_" + nFoto + ".png"); log.AppendLine($"  [foto t03_{rot}_{nFoto}]"); }
  }
}
