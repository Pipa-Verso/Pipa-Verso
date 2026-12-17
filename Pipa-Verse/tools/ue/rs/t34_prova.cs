// t34 PROVA (12/11, solo que faltava sob a grama da Laje Nova). Roda DENTRO de um Play já aberto com a cidade carregada; não entra/sai
// do Play, não mexe no save nem grava nada na cena. Para cada remendo de solo do t34 (agentes_12-11/t34_solo/remendos.tsv, até 4):
// põe o jogador no chão ao lado, desliga o CameraCinema, câmera olhando o remendo; foto ANTES (remendo desligado só na memória = vão de
// antes) e DEPOIS (remendo ligado); mede: raios de cima na área (quantos batem no solo novo) e tufos do G1 num raio de 6 m fora do
// chão > 1 cm. No fim religa tudo. Resultado em t34_solo/prova.txt; fotos t34_antes_*/t34_depois_* em historia/cap2/missao/fotos e cópia em
// t34_solo/fotos. Retorna na hora; a sequência leva ~12 s por remendo.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Text; using System.IO;
public static class Script {
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/missao/fotos/";
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t34_solo/";
  const string BYTES = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Vegetacao_G1/G1_Vegetacao_LajeNova.bytes";
  static StringBuilder sb; static int passo; static double t0; static List<string[]> alvos; static List<string> fotos;

  static GameObject Rem(string nome) => Resources.FindObjectsOfTypeAll<GameObject>().FirstOrDefault(g => g.name == nome && g.scene.isLoaded);
  static void Ligar(GameObject g, bool on) { if (!g) return; foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.enabled = on; foreach (var c in g.GetComponentsInChildren<Collider>(true)) c.enabled = on; }
  static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);

  static void Posicionar(string[] a) {
    var c = new Vector3(F(a[1]), F(a[2]), F(a[3])); float r = Mathf.Max(F(a[4]), F(a[5])) * 0.5f + 3f;
    Vector3 pe = c + new Vector3(r, 0, 0);
    foreach (var d in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back, (Vector3.right + Vector3.forward).normalized, (Vector3.left + Vector3.back).normalized }) {
      var p = c + d * r;
      if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var h, 6f) && !h.collider.name.StartsWith("T34_") && Mathf.Abs(h.point.y - c.y) < 1.2f) { pe = h.point; break; } }
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j) j.Teleportar(pe + Vector3.up * 0.05f);
    var cam = Camera.main; var cc = cam.GetComponent("CameraCinema") as Behaviour; if (cc) cc.enabled = false;
    var dir = (pe - c); dir.y = 0; dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.back;
    var pc = c + dir * (r + 2.5f) + Vector3.up * 3.2f;
    cam.transform.position = pc; cam.transform.rotation = Quaternion.LookRotation(c - pc);
  }
  static string Medir(string[] a) {
    var c = new Vector3(F(a[1]), F(a[2]), F(a[3])); float sx = F(a[4]), sz = F(a[5]);
    int tot = 0, noSolo = 0, nada = 0;
    for (float x = c.x - sx * 0.5f; x <= c.x + sx * 0.5f; x += 0.25f) for (float z = c.z - sz * 0.5f; z <= c.z + sz * 0.5f; z += 0.25f) {
      tot++; if (Physics.Raycast(new Vector3(x, c.y + 2f, z), Vector3.down, out var h, 12f)) { if (h.collider.name.StartsWith("T34_")) noSolo++; } else nada++; }
    var b = File.ReadAllBytes(BYTES); int n = System.BitConverter.ToInt32(b, 0); int perto = 0, fora = 0; float pior = 0;
    for (int i = 0; i < n; i++) { int o = 4 + i * 21; float x = System.BitConverter.ToSingle(b, o), y = System.BitConverter.ToSingle(b, o + 4), z = System.BitConverter.ToSingle(b, o + 8);
      if (Mathf.Abs(x - c.x) > sx * 0.5f + 6f || Mathf.Abs(z - c.z) > sz * 0.5f + 6f) continue; perto++;
      float bd = 99; foreach (var h in Physics.RaycastAll(new Vector3(x, y + 0.6f, z), Vector3.down, 1.2f)) bd = Mathf.Min(bd, Mathf.Abs(y - h.point.y));
      if (bd > 0.01f) fora++; if (bd < 90) pior = Mathf.Max(pior, bd); }
    return $"raios na caixa: {tot}, no solo novo {noSolo}, sem nada embaixo {nada} | tufos a 6 m: {perto}, fora do chão >1 cm {fora}, maior {pior * 1000:F0} mm";
  }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    if (!File.Exists(SAIDA + "remendos.tsv")) return "sem remendos.tsv (t34_cena não rodou?)";
    alvos = File.ReadAllLines(SAIDA + "remendos.tsv").Where(l => l.Trim().Length > 0).Select(l => l.Split('\t')).OrderByDescending(a => int.Parse(a[6])).Take(4).ToList();
    sb = new StringBuilder(); passo = 0; t0 = EditorApplication.timeSinceStartup; fotos = new List<string>();
    if (alvos.Count == 0) { File.WriteAllText(SAIDA + "prova.txt", "nenhum remendo"); return "nenhum remendo"; }
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return $"t34_prova começou ({alvos.Count} remendos, ~{alvos.Count * 12} s); resultado em {SAIDA}prova.txt";
  }
  // cada remendo: 0 desliga+posiciona, 1 (6 s) foto ANTES, 2 liga, 3 (2,5 s) mede+foto DEPOIS
  static void Tick() {
    if (!Application.isPlaying) { EditorApplication.update -= Tick; return; }
    double t = EditorApplication.timeSinceStartup; int k = passo / 4, f = passo % 4;
    if (k >= alvos.Count) {
      if (t - t0 < 3) return;
      EditorApplication.update -= Tick;
      foreach (var a in alvos) Ligar(Rem(a[0]), true);
      var cc = Camera.main.GetComponent("CameraCinema") as Behaviour; if (cc) cc.enabled = true;
      Directory.CreateDirectory(SAIDA + "fotos");
      foreach (var nm in fotos) { var o = FOTOS + nm + ".png"; if (File.Exists(o)) File.Copy(o, SAIDA + "fotos/" + nm + ".png", true); }
      sb.AppendLine("FIM: remendos religados, CameraCinema religado"); File.WriteAllText(SAIDA + "prova.txt", sb.ToString()); return;
    }
    double espera = f == 1 ? 6 : (f == 3 ? 2.5 : 0); if (t - t0 < espera) return;
    var al = alvos[k]; var g = Rem(al[0]);
    if (f == 0) { if (!g) sb.AppendLine($"[{al[0]}] NÃO ACHADO no Play (cena carregada antes da aplicação?)"); Ligar(g, false); Physics.SyncTransforms(); Posicionar(al); sb.AppendLine($"[{al[0]}] ANTES (solo desligado): {Medir(al)}"); }
    else if (f == 1) { Posicionar(al); var nm = "t34_antes_" + al[0]; ScreenCapture.CaptureScreenshot(FOTOS + nm + ".png"); fotos.Add(nm); sb.AppendLine($"[{al[0]}] foto {nm}.png"); }
    else if (f == 2) { Ligar(g, true); Physics.SyncTransforms(); Posicionar(al); }
    else { sb.AppendLine($"[{al[0]}] DEPOIS: {Medir(al)}"); var nm = "t34_depois_" + al[0]; ScreenCapture.CaptureScreenshot(FOTOS + nm + ".png"); fotos.Add(nm); sb.AppendLine($"[{al[0]}] foto {nm}.png"); }
    passo++; t0 = t; File.WriteAllText(SAIDA + "prova.txt", sb.ToString());
  }
}
