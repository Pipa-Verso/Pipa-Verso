// O12G — SÓ LÊ: (1) prédios LP_: o que cruza a caixa do corpo (OverlapBox) e (2) postes movidos: o que cruza a cápsula do poste.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  static bool Chao(string n) { n = n.ToLowerInvariant(); return n.Contains("calc") || n.Contains("passeio") || n.Contains("asfalto") || n.Contains("alameda") || n.Contains("terreno") || n.Contains("chao"); }
  public static string Run() {
    Physics.SyncTransforms(); var sb = new System.Text.StringBuilder(); int nP = 0, cP = 0, nQ = 0, cQ = 0;
    foreach (var bc in Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
      if (!bc.name.StartsWith("LP_")) continue; nP++;
      var c = bc.transform.TransformPoint(bc.center); var meia = Vector3.Scale(bc.size * 0.5f, bc.transform.lossyScale) - new Vector3(0.05f, 0.3f, 0.05f);
      var h = Physics.OverlapBox(c + Vector3.up * 0.3f, meia, bc.transform.rotation, ~0, QueryTriggerInteraction.Ignore).Where(x => x != bc && !x.transform.IsChildOf(bc.transform) && x.bounds.max.y > bc.transform.position.y + 1.2f).Select(x => x.name).Distinct().ToList();
      if (h.Count > 0) { cP++; sb.Append($"\nPRÉDIO {bc.name}: {string.Join(" ; ", h.Take(6))}"); } }
    var lista = JArray.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g/exportar/dentro_das_pegadas.json"));
    var nomes = new HashSet<string>(lista.Where(i => (string)i["tipo"] != "arvore").Select(i => ((string)i["objeto"]).Split('/').Last()));
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(t => nomes.Contains(t.name))) {
      nQ++; var meus = t.GetComponentsInChildren<Collider>(true);
      var h = Physics.OverlapCapsule(t.position + Vector3.up * 0.4f, t.position + Vector3.up * 8.5f, 0.3f, ~0, QueryTriggerInteraction.Ignore).Where(x => !meus.Contains(x) && !Chao(x.name) && !x.name.StartsWith("Fios_RE_") && !x.name.StartsWith("Ramal_RE_")).Select(x => x.name).Distinct().ToList();
      if (h.Count > 0) { cQ++; sb.Append($"\nPOSTE {t.name} {t.position}: {string.Join(" ; ", h.Take(6))}"); } }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g/div_conferir.txt", sb.ToString());
    return $"prédios {nP} (com algo dentro {cP}) | postes movidos {nQ} (com algo cruzando {cQ})";
  }
}
