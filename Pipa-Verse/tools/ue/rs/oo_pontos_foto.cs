// OO (06/11/2026): pontos da mão no referencial da IMAGEM da foto (x direita, y cima da imagem, z para o olho), para comparar com o Blender.
using UnityEngine; using UnityEditor; using System.Reflection; using System.Text;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static double t0; static bool feito; static PipaVerse.Jogo jogo; static StringBuilder sb = new StringBuilder(); static int n;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    if (ARG == "ini") { typeof(PipaVerse.Jogo).GetMethod("IniciarPrologo", F).Invoke(jogo, null); typeof(PipaVerse.Jogo).GetField("everLocked", F)?.SetValue(jogo, true); return "prólogo iniciado"; }
    typeof(PipaVerse.Jogo).GetMethod("OlharFoto", F).Invoke(jogo, null); t0 = EditorApplication.timeSinceStartup; feito = false; n = 0; sb.Clear();
    EditorApplication.update -= Tick; EditorApplication.update += Tick; return "ok";
  }
  static string P(Transform q, Vector3 eye, Vector3 p) {
    var nrm = -q.forward; if (Vector3.Dot(eye - q.position, nrm) < 0) nrm = -nrm; var r = p - q.position;
    return $"({Vector3.Dot(r, -q.right) * 1000:0.0}, {Vector3.Dot(r, -q.up) * 1000:0.0}, {Vector3.Dot(r, nrm) * 1000:0.0})"; }
  static void Tick() {
    double t = EditorApplication.timeSinceStartup - t0; if (t < 3.5 || feito) return;
    var g = GameObject.Find("foto_na_mao"); var jg = Object.FindFirstObjectByType<PipaVerse.Jogador>(); Animator an = null;
    foreach (var a in jg.GetComponentsInChildren<Animator>()) if (a.isHuman && a.gameObject.activeInHierarchy) { an = a; break; }
    if (g == null || an == null) { feito = true; return; }
    var q = g.transform.GetChild(0); var eye = Camera.main.transform.position;
    System.Func<string, Vector3> H = nm => { foreach (var tr in an.GetComponentsInChildren<Transform>()) if (tr.name == nm) return tr.position; return Vector3.zero; };
    System.Func<string, string, string> L = (x, y) => ((H(y) - H(x)).magnitude * 1000).ToString("0.0");
    if (n == 0) { string a1 = L("RightArm", "RightForeArm"), a2 = L("RightForeArm", "RightHand"), a3 = L("RightHand", "RightHandMiddle1"), a4 = L("RightHand", "RightHandThumb3"), a5 = L("Hips", "Head");
      sb.Append("escala avatar=" + an.transform.lossyScale + " raiz=" + an.transform.root.name + " " + an.transform.root.lossyScale + " braco=" + a1 + " antebraco=" + a2 + " mao_medio1=" + a3 + " mao_polegar3=" + a4 + " quadril_cabeca=" + a5 + " avatar=" + an.name + "\n"); }
    sb.Append($"t={t:0.00} escala quad={q.lossyScale} raiz-quad={(q.position - g.transform.position).magnitude * 1000:0.0}mm\n");
    foreach (var b in new[] { "RightHand", "RightHandThumb3", "RightHandIndex3", "RightHandMiddle3", "RightHandThumb2", "RightHandIndex2" })
      foreach (var tr in an.GetComponentsInChildren<Transform>()) if (tr.name == b) { sb.Append(b + " " + P(q, eye, tr.position) + "\n"); break; }
    if (++n >= 3) { feito = true; EditorApplication.update -= Tick; System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/production/qa/evidence/braco-foto-2026-11-06/pontos_mao_foto_unity.txt", sb.ToString()); }
  }
}
