// agente X: custo de UMA troca de célula em Play: alterna a célula (modo do X_custo.txt: "det" = só forceRenderingOff do detalhe,
// "dist" = só o enabled da versão distante, "ambos" = Mostrar) e mede os 10 quadros seguintes, 6 vezes. Streaming parado.
using System.Collections.Generic; using System.Linq; using UnityEditor; using UnityEngine; using PipaVerse.Mundo;
public static class Script {
  static SetorCidade c; static int passo, k; static List<string> r = new List<string>(); static List<float> q = new List<float>(); static string modo; static bool estado;
  public static string Run() {
    modo = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/X_setores/X_custo.txt").Trim();
    GameObject.Find("StreamingSetores").GetComponent<StreamingSetores>().enabled = false;
    var cam = Camera.main.transform.position;
    c = Object.FindObjectsByType<SetorCidade>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(x => x.Distancia(cam) > 150 && x.Distancia(cam) < 400).OrderByDescending(x => x.detalhe.Length).First();
    estado = c.Perto; passo = 0; k = 0; r.Clear(); q.Clear();
    EditorApplication.update -= Tick; EditorApplication.update += Tick; return $"célula {c.chave} det {c.detalhe.Length} perto {c.Perto}";
  }
  static void Tick() {
    if (k == 0) {
      estado = !estado; var sw = System.Diagnostics.Stopwatch.StartNew();
      if (modo == "det") foreach (var x in c.detalhe) x.forceRenderingOff = !estado;
      else if (modo == "dist") c.GetComponent<MeshRenderer>().enabled = !estado;
      else c.Mostrar(estado, true);
      r.Add($"troca {(estado ? "perto" : "longe")} {sw.Elapsed.TotalMilliseconds:F1} ms;"); q.Clear();
    } else q.Add(Time.unscaledDeltaTime * 1000f);
    if (++k < 12) return;
    r[r.Count - 1] += " quadros " + string.Join(",", q.Select(x => x.ToString("F0")));
    k = 0; if (++passo < 6) return;
    EditorApplication.update -= Tick;
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/X_setores/X_custo_" + modo + ".txt", $"célula {c.chave} det {c.detalhe.Length}\n" + string.Join("\n", r));
  }
}
