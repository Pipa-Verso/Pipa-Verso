// 12/11/2026 (t31, manobras bike 2): TECLAS REAIS (Input System, mesmo método do a9_zb: estado do teclado escrito no próprio
// passo do jogo) numa linha do tempo + REGISTRO QUADRO A QUADRO do Pedalar (velocidade, yaw, manobra, quadro, pulo) e da distância
// de cada MÃO à manopla da bike (mão = osso LeftHand/RightHand do avatar visível; manopla = centro da malha Grip/Grip.001).
// ARG: "rotulo|dur|Tecla:t0-t1,Tecla:t0-t1,...|fotos t,t,...|semPen"  (tempos em s de jogo a partir do início)
//  - rotulo vira o nome do log tools/agentes_12-11/t31_manobras_bike2/log_<rotulo>.txt e das fotos fotos/t31_<rotulo>_<n>.png
//  - "semPen" (opcional) desliga o SemPenetracao do jogador durante o teste (diagnóstico do braço) e religa no fim
// ARG "ler rotulo" devolve o log.
using UnityEngine; using UnityEditor; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using System.Reflection; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t31_manobras_bike2/";
  static string rot; static float dur, t0; static List<(Key k, float a, float b)> janelas; static List<float> fotos; static int nFoto; static bool semPen;
  static System.Text.StringBuilder log = new System.Text.StringBuilder(); static Behaviour pen; static PipaVerse.Jogador jog; static PipaVerse.Pedalar ped; static Animator an;
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  public static string Run() {
    if (ARG.StartsWith("ler ")) { var a = D + "log_" + ARG.Substring(4) + ".txt"; return System.IO.File.Exists(a) ? System.IO.File.ReadAllText(a) : "sem log"; }
    if (!Application.isPlaying) return "fora do Play";
    var p = ARG.Split('|'); var ci = System.Globalization.CultureInfo.InvariantCulture;
    rot = p[0]; dur = float.Parse(p[1], ci); janelas = new List<(Key, float, float)>();
    foreach (var w in p[2].Split(',')) { if (w.Trim() == "") continue; var kv = w.Split(':'); var ab = kv[1].Split('-'); janelas.Add(((Key)System.Enum.Parse(typeof(Key), kv[0]), float.Parse(ab[0], ci), float.Parse(ab[1], ci))); }
    fotos = p.Length > 3 && p[3].Trim() != "" ? p[3].Split(',').Select(x => float.Parse(x, ci)).ToList() : new List<float>(); nFoto = 0;
    semPen = p.Length > 4 && p[4] == "semPen";
    jog = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (jog == null) return "sem jogador"; ped = jog.GetComponent<PipaVerse.Pedalar>();
    var av = Object.FindFirstObjectByType<PipaVerse.Avatares.AvatarJogador>(); an = av != null ? av.AnimatorVisivel : null;
    pen = an != null ? (Behaviour)an.GetComponentInParent<PipaVerse.Avatares.SemPenetracao>() ?? an.GetComponentInChildren<PipaVerse.Avatares.SemPenetracao>() : null;
    if (pen != null && semPen) pen.enabled = false;
    Application.runInBackground = true;
    log.Clear(); log.AppendLine($"# {rot} montado={ped.Ativo} animador={(an != null ? an.name : "null")} semPenetracao={(pen != null ? pen.enabled.ToString() : "nao achei")}");
    log.AppendLine("t  fr  teclas  v(m/s)  yaw(°)  manobra q  pulando noAr  dMaoE dMaoD(cm)  x z");
    t0 = Time.time;
    InputSystem.onBeforeUpdate -= B; InputSystem.onBeforeUpdate += B; EditorApplication.update -= Q; EditorApplication.update += Q;
    return "rodando " + rot;
  }
  static Key[] Ativas(float t) => janelas.Where(w => t >= w.a && t < w.b).Select(w => w.k).Distinct().ToArray();
  static void B() {
    var kb = Keyboard.current; if (kb == null) return; float t = Time.time - t0;
    if (!Application.isPlaying || t >= dur) { InputSystem.onBeforeUpdate -= B; InputState.Change(kb, new KeyboardState(), InputUpdateType.Dynamic); return; }
    if (InputState.currentUpdateType == InputUpdateType.Dynamic) InputState.Change(kb, new KeyboardState(Ativas(t)), InputUpdateType.Dynamic);
  }
  static float Dist(HumanBodyBones b, string grip) {
    if (an == null || ped.Bike == null) return -1f; var m = an.GetBoneTransform(b); var g = ped.Bike.transform.Find(grip); if (m == null || g == null) return -1f;
    var r = g.GetComponent<Renderer>(); var c = r != null ? r.bounds.center : g.position; return Vector3.Distance(m.position, c) * 100f;
  }
  static int ultQ = -1;
  static void Q() {
    float t = Time.time - t0;
    if (!Application.isPlaying || t >= dur + 0.3f) { EditorApplication.update -= Q; if (pen != null) pen.enabled = true; System.IO.File.WriteAllText(D + "log_" + rot + ".txt", log.ToString()); return; }
    if (Time.frameCount == ultQ) return; ultQ = Time.frameCount;
    var ks = string.Join("", Ativas(t).Select(k => k.ToString()));
    float yaw = (float)G(ped, "yaw") * Mathf.Rad2Deg; float v = (float)G(ped, "v"); float q = (float)G(ped, "qMan");
    var pos = jog.transform.position;
    log.AppendLine($"{t:F2} {Time.frameCount} {ks,-6} {v,6:F2} {yaw,8:F1} {ped.ManobraAtual ?? "-",-12} {q,5:F1} {(bool)G(ped, "pulando")} {(bool)G(ped, "noAr")} {Dist(HumanBodyBones.LeftHand, "Grip"),6:F1} {Dist(HumanBodyBones.RightHand, "Grip.001"),6:F1} {pos.x:F2} {pos.z:F2}");
    if (nFoto < fotos.Count && t >= fotos[nFoto]) { nFoto++; ScreenCapture.CaptureScreenshot(D + "fotos/t31_" + rot + "_" + nFoto + ".png"); log.AppendLine($"  [foto t31_{rot}_{nFoto}]"); }
    if (log.Length % 20 == 0) System.IO.File.WriteAllText(D + "log_" + rot + ".txt", log.ToString());
  }
}
