// 12/11/2026 (t17 andar/correr): mede no Play a velocidade REAL do jogador a pé e o deslize do pé no apoio.
// ARG "segundos andar|correr rotulo" (ex.: "6 andar antes"). Usa Jogo.DirTeste/CorrerTeste (sem teclado), direção = frente do jogador.
// "ler rotulo" devolve o resumo gravado. Saída: tools/agentes_12-11/t17_andar/med_<rotulo>.txt (amostras) e res_<rotulo>.txt (resumo).
using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Linq;
public static class Script {
  const string ARG = "@ARG@"; const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t17_andar/";
  static double fim; static string rot; static Vector3 dirM; static float t0 = -1f, ultT = -1f; static int fotos;
  struct A { public float t, x, z, y, lx, ly, lz, rx, ry, rz, sp; public string an; public float esc; }
  static List<A> am = new List<A>();
  public static string Run() {
    var p = ARG.Split(' ');
    if (p[0] == "ler") return System.IO.File.Exists(PASTA + "res_" + p[1] + ".txt") ? System.IO.File.ReadAllText(PASTA + "res_" + p[1] + ".txt") : "sem resumo";
    if (!Application.isPlaying) return "fora do Play";
    var jog = PipaVerse.Jogador.Atual; if (jog == null) return "sem jogador";
    if (p.Length > 3) { var v = p[3].Split('/'); var ci0 = System.Globalization.CultureInfo.InvariantCulture; float va = float.Parse(v[0], ci0), vc = float.Parse(v[1], ci0);
      var ap = jog.GetComponent<PipaVerse.GTA4.AplicadorMovimento>(); if (ap != null && ap.parametros != null) { ap.parametros.andar = va; ap.parametros.correr = vc; } jog.andar = va; jog.correr = vc; }
    rot = p[2]; am.Clear(); t0 = -1f; ultT = -1f; fotos = 0;
    PipaVerse.Jogo.CorrerTeste = p[1] == "correr";
    float livre = 0f; dirM = Vector3.forward;
    for (int k = 0; k < 16; k++) { var d = Quaternion.Euler(0f, k * 22.5f, 0f) * Vector3.forward; float L = Physics.SphereCast(jog.transform.position + Vector3.up * 0.9f, 0.4f, d, out var hh, 80f, ~0, QueryTriggerInteraction.Ignore) ? hh.distance : 80f; if (L > livre) { livre = L; dirM = d; } }
    PipaVerse.Jogo.DirTeste = dirM;
    try { var jg = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = typeof(PipaVerse.Jogo).GetField("rig", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).GetValue(jg) as PipaVerse.CameraRig;
      var lado = Quaternion.Euler(0f, 65f, 0f) * dirM; if (rig != null) rig.yaw = Mathf.Atan2(lado.x, -lado.z); } catch { }
    fim = EditorApplication.timeSinceStartup + float.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture);
    EditorApplication.update -= Q; EditorApplication.update += Q;
    return $"medindo {ARG} andar={jog.andar} correr={jog.correr} livre={livre:F1} m dir={dirM}";
  }
  static Transform Pe(Animator a, bool esq) {
    var t = a.GetBoneTransform(esq ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);
    return t != null ? t : a.GetBoneTransform(esq ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
  }
  static void Q() {
    var jog = PipaVerse.Jogador.Atual;
    if (!Application.isPlaying || jog == null || EditorApplication.timeSinceStartup >= fim) { EditorApplication.update -= Q; PipaVerse.Jogo.DirTeste = null; PipaVerse.Jogo.CorrerTeste = false; Resumo(jog); return; }
    float t = Time.time; if (t == ultT) return; ultT = t; if (t0 < 0f) t0 = t;
    var an = jog.personagem != null ? jog.personagem.Animator : null; if (an == null) return;
    Transform l = Pe(an, true), r = Pe(an, false); if (l == null || r == null) return;
    if ((fotos == 0 && t - t0 >= 2.5f) || (fotos == 1 && t - t0 >= 2.8f)) { fotos++; ScreenCapture.CaptureScreenshot(PASTA + "fotos/t17_" + rot + "_" + fotos + ".png"); }
    var pos = jog.transform.position;
    am.Add(new A { t = t - t0, x = pos.x, y = pos.y, z = pos.z, lx = l.position.x, ly = l.position.y, lz = l.position.z, rx = r.position.x, ry = r.position.y, rz = r.position.z, sp = jog.speed, an = jog.personagem.Animacao, esc = 0f });
  }
  static void Resumo(PipaVerse.Jogador jog) {
    var ci = System.Globalization.CultureInfo.InvariantCulture; var sb = new System.Text.StringBuilder();
    foreach (var a in am) sb.AppendLine(string.Format(ci, "{0:F3} pos {1:F3} {2:F3} {3:F3} pe_e {4:F3} {5:F3} {6:F3} pe_d {7:F3} {8:F3} {9:F3} speed {10:F2} anim {11}", a.t, a.x, a.y, a.z, a.lx, a.ly, a.lz, a.rx, a.ry, a.rz, a.sp, a.an));
    System.IO.File.WriteAllText(PASTA + "med_" + rot + ".txt", sb.ToString());
    // regime: a partir de 1,5 s (já acelerou)
    var reg = am.Where(a => a.t >= 1.5f).ToList(); var res = new System.Text.StringBuilder();
    res.AppendLine($"rotulo={rot} amostras={am.Count} regime={reg.Count} andar={(jog != null ? jog.andar : -1)} correr={(jog != null ? jog.correr : -1)}");
    if (reg.Count > 10) {
      float dt = reg[reg.Count - 1].t - reg[0].t;
      float dist = new Vector2(reg[reg.Count - 1].x - reg[0].x, reg[reg.Count - 1].z - reg[0].z).magnitude;
      res.AppendLine(string.Format(ci, "velocidade_real={0:F3} m/s ({1:F2} m em {2:F2} s) · speed_medio_jogador={3:F3} · anim={4}", dist / dt, dist, dt, reg.Average(a => a.sp), string.Join(",", reg.Select(a => a.an).Distinct())));
      foreach (bool esq in new[] { true, false }) {
        float minY = reg.Min(a => (esq ? a.ly : a.ry) - a.y);
        var desl = new List<float>(); var frente = new List<float>(); int apoios = 0; bool emApoio = false;
        for (int i = 1; i < reg.Count; i++) {
          var a = reg[i]; var b = reg[i - 1]; float h = (esq ? a.ly : a.ry) - a.y; float ddt = a.t - b.t; if (ddt <= 0f) continue;
          bool apoio = h <= minY + 0.02f;   // pé a ≤ 2 cm da altura mais baixa dele = apoiado
          if (apoio && !emApoio) apoios++; emApoio = apoio;
          if (apoio) { float vx = (esq ? a.lx - b.lx : a.rx - b.rx) / ddt, vz = (esq ? a.lz - b.lz : a.rz - b.rz) / ddt; desl.Add(new Vector2(vx, vz).magnitude); frente.Add(vx * dirM.x + vz * dirM.z); }
        }
        float med = desl.Count > 0 ? desl.OrderBy(v => v).ElementAt(desl.Count / 2) : -1f;
        res.AppendLine(string.Format(ci, "pe_{0}: amostras_apoio={1} apoios={2} ({3:F2}/s) deslize_mediano_no_apoio={4:F3} m/s media={5:F3} m/s · na_direcao_do_passo(mediana, + = pe escorrega pra frente)={6:F3} m/s", esq ? "esq" : "dir", desl.Count, apoios, apoios / dt, med, desl.Count > 0 ? desl.Average() : -1f, frente.Count > 0 ? frente.OrderBy(v => v).ElementAt(frente.Count / 2) : 0f));
      }
    }
    System.IO.File.WriteAllText(PASTA + "res_" + rot + ".txt", res.ToString());
  }
}
