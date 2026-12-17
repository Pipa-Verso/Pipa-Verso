// OO (06/11/2026): grava a câmera do jogo na cena da foto do Prólogo (pegar, subir, olhar, soltar). ARG: ini | gravar_<rotulo>
// Só ScreenCapture da câmera DO JOGO; a câmera não é mexida (só lida no beginCameraRendering de cada quadro).
// Time.captureFramerate = 30 durante a gravação: o jogo anda em passos fixos de 1/30 s, como num PC a 30 fps, mesmo com o
// editor lento (o tempo do jogo e o unscaledDeltaTime da corrotina da foto andam 33 ms por quadro).
using UnityEngine; using UnityEditor; using UnityEngine.Rendering;
using System.Reflection; using System.Collections.Generic; using System.Text;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string DIR = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/braco-foto-2026-11-06/camera/";
  const float ANTES = 0.6f, PASSO = 0.25f, FIM = 9.0f, PASSAR_FALA = 6.5f;
  static int k, passou, q0; static bool chamou; static string rot;
  static StringBuilder sb = new StringBuilder(); static Vector3 pAnt; static Quaternion rAnt; static bool tem; static int quadros;
  static float maxSalto, maxGiro, maxSaltoT, maxGiroT, maxAng, maxAngT; static Transform raizJog, cabeca;
  static PipaVerse.Jogo jogo; static PipaVerse.Jogador jg; static Vector3? faceLocal, cimaLocal;
  static string V(Vector3 v) => string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.0000},{1:0.0000},{2:0.0000}", v.x, v.y, v.z);
  static double T() => (Time.frameCount - q0) / 30.0 - ANTES;

  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    if (ARG == "ini") { typeof(PipaVerse.Jogo).GetMethod("IniciarPrologo", F).Invoke(jogo, null); typeof(PipaVerse.Jogo).GetField("everLocked", F)?.SetValue(jogo, true); return "prólogo iniciado"; }
    rot = ARG.Replace("gravar_", "");
    System.IO.Directory.CreateDirectory(DIR + rot);
    jg = Object.FindFirstObjectByType<PipaVerse.Jogador>(); raizJog = jg.transform;
    cabeca = null; foreach (var a in jg.GetComponentsInChildren<Animator>()) if (a.isHuman && a.gameObject.activeInHierarchy) { cabeca = a.GetBoneTransform(HumanBodyBones.Head); break; }
    sb.Clear(); tem = false; quadros = 0; maxSalto = maxGiro = maxAng = 0; chamou = false; passou = 0; k = 0; faceLocal = null; cimaLocal = null;
    sb.Append("t_s;quadro;dt_ms;cam_x;cam_y;cam_z;yaw;pitch;salto_mm;giro_graus;near;far;clear;cam_cabeca_mm;colide;foto_na_mao;dist_foto_mm;olhos_atraso_mm;ang_rosto_foto;foto_a_frente_mm;pitch_ideal;olhos;foto;rosto;cimaCab;frenteCorpo\n");
    Time.captureFramerate = 30; q0 = Time.frameCount;
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    RenderPipelineManager.beginCameraRendering -= Ver; RenderPipelineManager.beginCameraRendering += Ver;
    return "gravando " + rot;
  }

  static void Ver(ScriptableRenderContext c, Camera cam) {
    if (cam != Camera.main) return;
    double t = T();
    var p = cam.transform.position; var r = cam.transform.rotation; var e = r.eulerAngles;
    float salto = tem ? (p - pAnt).magnitude * 1000f : 0f, giro = tem ? Quaternion.Angle(r, rAnt) : 0f;
    if (tem && salto > maxSalto) { maxSalto = salto; maxSaltoT = (float)t; }
    if (tem && giro > maxGiro) { maxGiro = giro; maxGiroT = (float)t; }
    pAnt = p; rAnt = r; tem = true; quadros++;
    string col = "";
    foreach (var h in Physics.OverlapSphere(p, 0.06f, ~0, QueryTriggerInteraction.Ignore)) if (!h.transform.IsChildOf(raizJog)) col += h.name + "|";
    var f = GameObject.Find("foto_na_mao");
    // olhos e rosto NESTE quadro (pose já aplicada): atraso da câmera e ângulo entre o rosto e a direção da foto
    float atraso = -1, angRosto = -1, frenteMm = 0, pitchIdeal = 0; string vet = ";;;;";
    var ol = typeof(PipaVerse.Jogo).GetField("olhoLocal", F).GetValue(jogo) as Vector3?;
    if (cabeca != null && faceLocal == null && f != null) faceLocal = cabeca.InverseTransformDirection(PipaVerse.Tri.Frente(jg.facing));
    if (cabeca != null && ol.HasValue && f != null && faceLocal.HasValue) {
      var olhos = cabeca.position + cabeca.TransformDirection(ol.Value); atraso = (p - olhos).magnitude * 1000f;
      var dirF = f.transform.position - olhos; angRosto = Vector3.Angle(cabeca.TransformDirection(faceLocal.Value), dirF);
      if (angRosto > maxAng) { maxAng = angRosto; maxAngT = (float)t; }
      frenteMm = Vector3.Dot(dirF, PipaVerse.Tri.Frente(jg.facing)) * 1000f; if (cimaLocal == null) cimaLocal = cabeca.InverseTransformDirection(Vector3.up);
      vet = V(olhos) + ";" + V(f.transform.position) + ";" + V(cabeca.TransformDirection(faceLocal.Value)) + ";" + V(cabeca.TransformDirection(cimaLocal.Value)) + ";" + V(PipaVerse.Tri.Frente(jg.facing)); pitchIdeal = -Mathf.Asin(Mathf.Clamp(dirF.normalized.y, -1, 1)) * Mathf.Rad2Deg; }
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    sb.Append(string.Format(ci, "{0:0.000};{1};{2:0.0};{3:0.000};{4:0.000};{5:0.000};{6:0.0};{7:0.0};{8:0.0};{9:0.00};{10:0.000};{11:0.0};{12};{13:0};{14};{15};{16:0};{17:0};{18:0.0};{19:0};{20:0.0};{21}\n",
      t, Time.frameCount, Time.unscaledDeltaTime * 1000f, p.x, p.y, p.z, e.y, e.x > 180 ? e.x - 360 : e.x, salto, giro, cam.nearClipPlane, cam.farClipPlane, cam.clearFlags,
      cabeca != null ? (p - cabeca.position).magnitude * 1000f : -1f, col, f != null, f != null ? (f.transform.position - p).magnitude * 1000f : -1f, atraso, angRosto, frenteMm, pitchIdeal, vet));
  }

  static void Tick() {
    double t = T();
    if (!chamou && t >= 0) { chamou = true; typeof(PipaVerse.Jogo).GetMethod("OlharFoto", F).Invoke(jogo, null); }
    // passa as falas da foto (como o E do jogador) para ver a câmera voltar quando ele solta a foto
    if (passou < 6 && t >= PASSAR_FALA + passou * 0.15) { passou++; Passar(); }
    float tf = -ANTES + k * PASSO;
    if (t >= tf && tf <= FIM) { ScreenCapture.CaptureScreenshot(DIR + rot + "/" + $"{k:00}_{(tf < 0 ? "m" : "")}{Mathf.Abs(tf):0.00}s.png"); k++; }
    if (t > FIM + 0.3) {
      EditorApplication.update -= Tick; RenderPipelineManager.beginCameraRendering -= Ver; Time.captureFramerate = 0;
      System.IO.File.WriteAllText(DIR + rot + "/camera_quadros.csv", sb.ToString());
      System.IO.File.WriteAllText(DIR + rot + "/resumo.txt", $"quadros={quadros} (30 fps fixos) maior salto={maxSalto:0.0} mm em t={maxSaltoT:0.00}s, maior giro={maxGiro:0.00}° em t={maxGiroT:0.00}s, maior ângulo rosto×foto={maxAng:0.0}° em t={maxAngT:0.00}s\n");
    }
  }
  static void Passar() {
    var d = Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>(); if (d == null) return;
    var m = typeof(PipaVerse.Demo.Dialogo).GetMethod("Avancar", F);
    if (m != null && m.GetParameters().Length == 0) m.Invoke(d, null);
  }
}
