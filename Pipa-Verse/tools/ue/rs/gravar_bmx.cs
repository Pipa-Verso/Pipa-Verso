// 14/10/2026: gravador PASSIVO (não move nada): registra a cada quadro, enquanto o jogador está na BMX, estado do Pedalar, posição e
// direção da bike e do jogador, renderers visíveis, clipe de pose e mudanças (montar/desmontar, pulo). 120 s. Log: tools/ue/fotos_bmx/gravacao_bmx.txt
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script {
  static double t0; static System.Text.StringBuilder log = new System.Text.StringBuilder(); static string arq = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_bmx/gravacao_bmx.txt";
  static string ult = ""; static int n; static Vector3 pAnt; static bool ativoAnt;
  const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance;
  public static string Run() { if (!EditorApplication.isPlaying) return "fora do Play"; t0 = EditorApplication.timeSinceStartup; log.Clear(); n = 0; ult = ""; System.IO.File.WriteAllText(arq, "gravando\n"); EditorApplication.update -= Tick; EditorApplication.update += Tick; return "gravando 120 s"; }
  static void Tick() {
    double t = EditorApplication.timeSinceStartup - t0;
    if (!EditorApplication.isPlaying || t > 120) { EditorApplication.update -= Tick; Salvar(); return; }
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return;
    var ped = j.GetComponent<PipaVerse.Pedalar>(); if (ped == null) return;
    if (ped.Ativo != ativoAnt) { log.AppendLine($"{t:0.00}s {(ped.Ativo ? "MONTOU" : "DESMONTOU")} jogador={j.transform.position:F2} congelado={j.congelado} poseFixa={j.poseFixa ?? "null"} escalando={j.Escalando} nadando={j.Nadando}"); ativoAnt = ped.Ativo; Salvar(); }
    if (!ped.Ativo) return;
    var bike = F<PipaVerse.Bicicleta>(ped, "bike"); if (bike == null) return;
    float yaw = F<float>(ped, "yaw"); var f = PipaVerse.Tri.Frente(yaw); var bf = bike.transform.forward; bf.y = 0; bf.Normalize();
    int vis = bike.GetComponentsInChildren<Renderer>().Count(r => r.enabled && r.isVisible), tot = bike.GetComponentsInChildren<Renderer>().Length;
    float dist = Vector3.Distance(bike.transform.position, j.transform.position);
    string est = $"pulando={ped.Pulando} noAr={F<bool>(ped,"noAr")} empina={ped.Empinando:0.0} clipe={j.PoseClipe} fase={F<object>(ped,"fase")}";
    var p = j.transform.position; float salto = n > 0 ? Vector3.Distance(p, pAnt) : 0f; pAnt = p; n++;
    bool anormal = vis == 0 || dist > 1.5f || salto > 1.0f || Vector3.Dot(f, bf) < 0.9f || !bike.gameObject.activeInHierarchy;
    if (est != ult || anormal || n % 15 == 0)
      log.AppendLine($"{t:0.00}s {est} q={F<float>(ped,"qPulo"):0} v={F<float>(ped,"v"):0.00} vy={F<float>(ped,"vy"):0.00} | bike={bike.transform.position:F2} ativa={bike.gameObject.activeInHierarchy} vis={vis}/{tot} dir·={Vector3.Dot(f,bf):0.00} pitch={Mathf.Asin(Mathf.Clamp(bike.transform.forward.y,-1,1))*Mathf.Rad2Deg:0.0} | jog={p:F2} dist={dist:0.00} salto={salto:0.00}{(anormal ? "  <<< ANORMAL" : "")}");
    ult = est;
    if (anormal || n % 15 == 0) Salvar();
  }
  static T F<T>(object o, string nm) { var fl = o.GetType().GetField(nm, BF); return fl != null ? (T)fl.GetValue(o) : default; }
  static void Salvar() { System.IO.File.WriteAllText(arq, log.ToString()); }
}
