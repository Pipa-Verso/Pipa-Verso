// [19/10/2026] Eduardo: "esqueceu de remover as janelas dos edifícios que foram substituídos". Os Predio_Q* tinham janelas/
// portas/vasos instanciados FORA do grupo do prédio. Acha todo Renderer cujo centro cai dentro da caixa de um dos 95 lotes
// trocados (tools/predios_centro/lotes_trocados.txt, +0,6 m de folga em x/z), que não seja dos prédios novos/refeitos, da
// malha viária nem maior que o próprio lote. listar = "listar" (só lista, agrupado pelo pai) ou "apagar" (apaga a raiz de
// cada sobra = o objeto filho direto do grupo onde ele está, salva e conta !u!115).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    bool apagar = "listar" == "apagar";
    var I = System.Globalization.CultureInfo.InvariantCulture;
    var lotes = System.IO.File.ReadAllLines("D:/Pipa Verse/Pipa-Verse/tools/predios_centro/lotes_trocados.txt")
      .Where(l => l.Contains("|")).Select(l => { var a = l.Split('|'); var mn = new Vector3(float.Parse(a[1], I), float.Parse(a[2], I), float.Parse(a[3], I)); var mx = new Vector3(float.Parse(a[4], I), float.Parse(a[5], I), float.Parse(a[6], I)); var b = new Bounds(); b.SetMinMax(mn - new Vector3(0.6f, 0.3f, 0.6f), mx + new Vector3(0.6f, 1f, 0.6f)); return b; }).ToList();
    var achados = new HashSet<Transform>();
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      string cam = r.name; for (var p = r.transform.parent; p; p = p.parent) cam = p.name + "/" + cam;
      if (cam.Contains("/PrediosNovos/") || cam.Contains("/PrediosReais/") || cam.Contains("MalhaViaria") || cam.Contains("Elevadores_Torres")) continue;
      var c = r.bounds.center;
      foreach (var b in lotes) {
        if (!b.Contains(c)) continue;
        if (r.bounds.size.x > b.size.x * 1.1f || r.bounds.size.z > b.size.z * 1.1f) break;   // chão/quadra: maior que o lote
        // raiz da sobra: sobe até o filho direto de um grupo (pai com muitos filhos) — a janela/vaso inteira
        var t = r.transform; while (t.parent && t.parent.childCount < 8 && t.parent.parent) t = t.parent;
        achados.Add(t); break;
      }
    }
    var grupos = achados.GroupBy(t => (t.parent ? t.parent.name : "(raiz)")).OrderByDescending(g => g.Count());
    var resumo = string.Join("; ", grupos.Select(g => $"{g.Key}: {g.Count()} ({string.Join(",", g.Select(t => System.Text.RegularExpressions.Regex.Replace(t.name, @"[ ._]?\d+$", "")).Distinct().Take(6))})"));
    if (!apagar) return $"sobras {achados.Count} — {resumo}";
    var cena = SceneManagement_Cena(); if (cena.isDirty) return "ERRO: cena suja ao entrar";
    var bk = "D:/Pipa Verse/Pipa-Verse/Backups/cena_antes_sobras_predios_1910.unity";
    if (!System.IO.File.Exists(bk)) System.IO.File.Copy(System.IO.Path.GetFullPath(cena.path), bk);
    int n = 0; foreach (var t in achados) if (t) { Object.DestroyImmediate(t.gameObject); n++; }
    EditorSceneManager.MarkSceneDirty(cena); bool salvo = EditorSceneManager.SaveScene(cena);
    int u115 = System.Text.RegularExpressions.Regex.Matches(System.IO.File.ReadAllText(System.IO.Path.GetFullPath(cena.path)), @"--- !u!115 ").Count;
    return $"apagadas {n} sobras, salvo={salvo}, blocos !u!115={u115} — {resumo}";
  }
  static UnityEngine.SceneManagement.Scene SceneManagement_Cena() => GameObject.Find("ReeloCityBairros").scene;
}
