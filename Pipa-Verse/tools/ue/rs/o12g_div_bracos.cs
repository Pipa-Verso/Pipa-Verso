// O12G — postes de iluminação movidos: se o BRAÇO (colisor do poste) entra no corpo de algum prédio LP_, gira o poste 180° em Y
// (braço para a rua) e confere de novo. Depois lista, para os 19 postes da lista, o que ainda cruza. Não grava a cena.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  static bool Chao(string n) { n = n.ToLowerInvariant(); return n.Contains("calc") || n.Contains("passeio") || n.Contains("asfalto") || n.Contains("alameda") || n.Contains("terreno") || n.Contains("chao") || n.Contains("frestas"); }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var lista = JArray.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g/exportar/dentro_das_pegadas.json"));
    var bairro = GameObject.Find("ReeloCityBairros/Bairro_Centro").transform; var rede = GameObject.Find("ReeloCityBairros/RedeEletrica");
    var re = rede.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Poste_RE_")).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
    var corpos = Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(b => b.name.StartsWith("LP_")).ToList();
    List<string> Cruza(Transform t) { Physics.SyncTransforms(); var meus = t.GetComponentsInChildren<Collider>(true); var r = new List<string>();
      foreach (var c in meus) foreach (var b in corpos) if (Physics.ComputePenetration(c, c.transform.position, c.transform.rotation, b, b.transform.position, b.transform.rotation, out _, out _)) r.Add(b.name);
      var h = Physics.OverlapCapsule(t.position + Vector3.up * 0.4f, t.position + Vector3.up * 8.5f, 0.3f, ~0, QueryTriggerInteraction.Ignore).Where(x => !meus.Contains(x) && !Chao(x.name) && !x.name.StartsWith("Fios_RE_") && !x.name.StartsWith("Ramal_RE_") && !x.name.StartsWith("Descida_RE_")).Select(x => x.name);
      r.AddRange(h); return r.Distinct().ToList(); }
    var log = new List<string>(); int girados = 0, ruins = 0, n = 0;
    foreach (var it in lista) {
      var tipo = (string)it["tipo"]; if (tipo == "arvore") continue; var nome = ((string)it["objeto"]).Split('/').Last();
      var t = tipo == "poste_rede" ? (re.TryGetValue(nome, out var x) ? x : null) : bairro.Find(nome); if (t == null) { log.Add($"{nome}: não achado"); ruins++; continue; } n++;
      var c0 = Cruza(t);
      if (c0.Count > 0 && tipo == "poste_centro") { Undo.RecordObject(t, "o12g"); t.rotation = Quaternion.Euler(0, 180, 0) * t.rotation; girados++; var c1 = Cruza(t);
        log.Add($"{nome}: cruzava {string.Join(",", c0)} -> girado 180° -> {(c1.Count == 0 ? "livre" : "AINDA " + string.Join(",", c1))}"); if (c1.Count > 0) ruins++; }
      else if (c0.Count > 0) { log.Add($"{nome}: CRUZA {string.Join(",", c0)}"); ruins++; }
      else log.Add($"{nome}: livre em {t.position}"); }
    if (girados > 0) UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g/div_bracos.txt", string.Join("\n", log));
    return $"postes conferidos {n}, girados {girados}, ainda cruzando {ruins}";
  }
}
