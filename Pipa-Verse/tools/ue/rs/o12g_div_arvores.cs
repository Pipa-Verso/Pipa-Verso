// O12G (13/11) — apaga as árvores/palmeiras de dentro_das_pegadas.json SÓ se a posição REAL (no editor) estiver dentro da pegada
// do prédio novo (raiz LP_<nome> + giro + pegada_m de integracao_lp.json, com 0,5 m do raio da copa/tronco). Não grava a cena.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var lista = JArray.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g/exportar/dentro_das_pegadas.json"));
    var integ = JObject.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g/exportar/integracao_lp.json"));
    var raizes = Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(l => l.name.StartsWith("LP_")).ToDictionary(l => l.name, l => l.transform);
    var bairro = GameObject.Find("ReeloCityBairros/Bairro_Centro"); var log = new List<string>(); int apagadas = 0, fora = 0, nao = 0;
    foreach (var it in lista) {
      if ((string)it["tipo"] != "arvore") continue;
      var nome = ((string)it["objeto"]).Split('/').Last(); var pred = (string)it["predio"];
      var t = bairro ? bairro.transform.Find(nome) : null;
      if (t == null) { nao++; log.Add($"{nome}: NÃO ACHADO"); continue; }
      var r = raizes[pred]; var peg = integ[pred.Substring(3)]["pegada_m"].ToObject<float[]>();
      var loc = r.InverseTransformPoint(t.position);
      bool dentro = Mathf.Abs(loc.x) < peg[0] / 2 + 0.5f && Mathf.Abs(loc.z) < peg[1] / 2 + 0.5f;
      if (!dentro) { fora++; log.Add($"{nome}: real {t.position} FORA da pegada de {pred} (local {loc}) — fica"); continue; }
      log.Add($"{nome}: real {t.position} dentro de {pred} — APAGADA"); Object.DestroyImmediate(t.gameObject); apagadas++;
    }
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g/div_arvores.txt", string.Join("\n", log));
    return $"apagadas {apagadas} | fora da pegada (ficam) {fora} | não achadas {nao}";
  }
}
