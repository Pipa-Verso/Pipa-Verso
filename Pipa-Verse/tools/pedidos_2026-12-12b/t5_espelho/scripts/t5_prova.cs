// T5 (pedido 12/12b) — prova no Play, com "O espelho" já aberto pelo t5_sonda.cs ("abrir"). Só lê e fotografa; não grava nada no projeto.
// @ARG@ = "a3 <sub>" (cada traço da sub-aba em −1, 0, +1, foto de cada) | "a5" | "a6" | "a7" | "a8"
// Resultado em tools/pedidos_2026-12-12b/t5_espelho/prova/<fase>.txt e fotos t5_<fase>_*.png na mesma pasta.
using System; using System.Collections.Generic; using System.Linq; using System.Reflection; using System.Text; using UnityEngine; using UnityEngine.UI; using UnityEditor;
public static class Script {
  const BindingFlags P = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
  const string Pasta = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t5_espelho/prova/";
  static PipaVerse.Demo.CriacaoGenies cri; static PipaVerse.Avatares.AvatarJogador av; static Type T = typeof(PipaVerse.Demo.CriacaoGenies);
  static List<(int espera, Action a)> passos = new List<(int, Action)>(); static int conta; static StringBuilder log = new StringBuilder(); static string fase;
  static List<Slider> Sliders() => UnityEngine.Object.FindObjectsByType<Slider>(FindObjectsSortMode.None).Where(s => s.name == "deslizante" && s.isActiveAndEnabled).OrderBy(s => -s.transform.position.y).ToList();
  static string Id(Slider s) => s.transform.parent.name.Replace("traco_", "");
  static float Atr(string id) { av.Montado.atributos.TryGetValue(id, out var v); return v; }
  static void Foto(string n) => ScreenCapture.CaptureScreenshot(Pasta + "t5_" + fase + "_" + n + ".png");
  static void Sub(string id) {
    var tAba = T.GetNestedType("Aba", BindingFlags.NonPublic);
    T.GetMethod("MudarAba", P).Invoke(cri, new[] { Enum.ToObject(tAba, id == "medidas" ? 0 : 3) });
    T.GetMethod("MudarSub", P).Invoke(cri, new object[] { id });
  }
  static void Passo(int espera, Action a) => passos.Add((espera, a));

  public static string Run() {
    if (!EditorApplication.isPlaying) return "só no Play";
    var a = "@ARG@".Trim().Split(' '); fase = a[0] + (a.Length > 1 ? "_" + a[1] : "");
    var jogo = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
    cri = (PipaVerse.Demo.CriacaoGenies)typeof(PipaVerse.Jogo).GetField("criacaoGenies", P).GetValue(jogo);
    av = (PipaVerse.Avatares.AvatarJogador)T.GetField("avatar", P).GetValue(cri);
    if (!cri.Aberto) return "espelho fechado";
    System.IO.Directory.CreateDirectory(Pasta); passos.Clear(); log.Clear(); conta = 0;
    var status = (Text)T.GetField("statusTexto", P).GetValue(cri);
    switch (a[0]) {
      case "a3": {
        Sub(a[1]);
        Passo(3, () => {
          foreach (var s in Sliders()) {
            var s0 = s; var id = Id(s0); float antes = s0.value;
            foreach (var v in new[] { -1f, 0f, 1f }) {
              float vv = v;
              Passo(0, () => s0.value = vv);
              Passo(8, () => { log.AppendLine($"{id} valor={s0.value:F2} atributo={Atr(id):F2}"); Foto(id + "_" + (vv < 0 ? "menos1" : vv > 0 ? "mais1" : "zero")); });
            }
            Passo(3, () => s0.value = antes);
          }
        });
        break;
      }
      case "a5": {
        Sub("olhos");
        Passo(3, () => {
          var s = Sliders()[0]; var id = Id(s); float antes = s.value;
          for (int i = 1; i <= 20; i++) { float v = i * 0.03f; Passo(0, () => s.value = v); Passo(1, () => { }); }
          Passo(1, () => { log.AppendLine($"último quadro do arraste: valor={s.value:F3} atributo={Atr(id):F3}"); Foto("ultimo_quadro"); });
          Passo(10, () => { log.AppendLine($"10 quadros depois: valor={s.value:F3} atributo={Atr(id):F3}"); Foto("10_quadros_depois"); });
          Passo(0, () => s.value = 0.04f);
          Passo(10, () => { log.AppendLine($"solto em 0,04 (encaixe no meio): valor={s.value:F3} atributo={Atr(id):F3}"); Foto("encaixe_meio"); });
          Passo(0, () => s.value = antes);
        });
        break;
      }
      case "a6": {
        foreach (var sub in new[] { "olhos", "sobrancelhas", "nariz", "boca", "queixo", "medidas" }) {
          var sb = sub;
          Passo(0, () => Sub(sb));
          Passo(4, () => {
            var s = Sliders()[0]; var id = Id(s); float antes = s.value;
            var mais = s.transform.parent.Find("mais").GetComponent<Button>(); var menos = s.transform.parent.Find("menos").GetComponent<Button>();
            s.value = 0f; var seq = new List<string>();
            mais.onClick.Invoke(); seq.Add($"{s.value:F2}"); mais.onClick.Invoke(); seq.Add($"{s.value:F2}");
            menos.onClick.Invoke(); seq.Add($"{s.value:F2}"); menos.onClick.Invoke(); seq.Add($"{s.value:F2}");
            log.AppendLine($"{sb}/{id}: de 0 → + {seq[0]} → + {seq[1]} → − {seq[2]} → − {seq[3]} (atributo {Atr(id):F2})");
            s.value = antes;
          });
        }
        Passo(4, () => Foto("depois_botoes"));
        break;
      }
      case "a7": {
        Sub("olhos");
        for (int i = 1; i <= 3; i++) {
          int n = i;
          Passo(6, () => T.GetMethod("Aleatorio", P).Invoke(cri, null));
          Passo(12, () => {
            var ss = Sliders(); var dif = ss.Where(s => Mathf.Abs(Mathf.Clamp(Atr(Id(s)), -1f, 1f) - s.value) > 0.01f).Select(Id).ToList();
            log.AppendLine($"Aleatório {n}: status='{status.text}' controles={ss.Count} valores≠atributo: {(dif.Count == 0 ? "nenhum" : string.Join(",", dif))} " +
                           string.Join(" ", ss.Select(s => $"{Id(s)}={s.value:F2}")));
            Foto("aleatorio_" + n);
          });
        }
        break;
      }
      case "a8": {
        Sub("olhos");
        var alvo = new Dictionary<string, float>();
        Passo(3, () => {
          var ss = Sliders(); float[] vs = { 0.75f, -0.5f, 0.5f };
          for (int i = 0; i < 3; i++) { ss[i].value = vs[i]; alvo[Id(ss[i])] = vs[i]; }
        });
        Passo(6, () => Foto("antes_confirmar"));
        Passo(2, () => T.GetMethod("TesteConfirmar", P).Invoke(cri, null));
        Passo(20, () => {
          log.AppendLine($"espelho aberto depois de Era eu mesmo: {cri.Aberto}");
          foreach (var kv in alvo) log.AppendLine($"{kv.Key}: escolhido {kv.Value:F2} → no jogador {Atr(kv.Key):F2}");
          Foto("quarto_depois");
        });
        break;
      }
      default: return "fase? " + a[0];
    }
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return $"rodando {fase} ({passos.Count} passos)";
  }

  static void Tick() {
    if (!EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
    if (passos.Count == 0) { EditorApplication.update -= Tick; System.IO.File.WriteAllText(Pasta + fase + ".txt", log.ToString()); return; }
    if (conta < passos[0].espera) { conta++; return; }
    var p = passos[0]; passos.RemoveAt(0); conta = 0;
    try { p.a(); } catch (Exception e) { log.AppendLine("ERRO: " + e.Message); }
  }
}
