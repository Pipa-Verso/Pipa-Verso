// Fotografa (ou compara) o estado das peças da sessão das lojas: ligado/desligado + malha de cada objeto sob as raízes protegidas.
// Arg por arquivo tools/ue/estado_lojas_modo.txt: "gravar" ou "comparar". Saída tools/ue/estado_lojas.json
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.IO;
public static class Script { public static string Run() {
  var modo = File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/estado_lojas_modo.txt").Trim(); var arq = "D:/Pipa Verse/Pipa-Verse/tools/ue/estado_lojas.json";
  string[] raizes = { "ReeloCityBairros/Bairro_Vila/Lojas_Reelo", "ReeloCityBairros/Bairro_Vila/Vila_Casas", "ReeloCityBairros/Bairro_Vila/Vila_Rua", "Interiores" };
  var est = new SortedDictionary<string, string>();
  foreach (var rn in raizes) { var r = GameObject.Find(rn); if (r == null) { foreach (var g in Resources.FindObjectsOfTypeAll<GameObject>()) if (g.scene.IsValid() && Caminho(g.transform) == rn) r = g; } if (r == null) { est[rn] = "AUSENTE"; continue; }
    foreach (var t in r.GetComponentsInChildren<Transform>(true)) { var mf = t.GetComponent<MeshFilter>(); est[Caminho(t)] = (t.gameObject.activeSelf ? "1" : "0") + "|" + (mf && mf.sharedMesh ? AssetDatabase.GetAssetPath(mf.sharedMesh) + "#" + mf.sharedMesh.name : ""); } }
  if (modo == "gravar") { File.WriteAllText(arq, Newtonsoft.Json.JsonConvert.SerializeObject(est)); return $"gravado: {est.Count} objetos"; }
  var antes = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(arq));
  var dif = antes.Where(kv => !est.TryGetValue(kv.Key, out var v) || v != kv.Value).Select(kv => $"{kv.Key}: {kv.Value} -> {(est.TryGetValue(kv.Key, out var v2) ? v2 : "SUMIU")}").ToList();
  var novos = est.Keys.Where(k => !antes.ContainsKey(k)).ToList();
  return $"comparados {antes.Count}; diferentes {dif.Count}; novos {novos.Count} | " + string.Join(" || ", dif.Take(15)) + " | novos: " + string.Join(", ", novos.Take(10)); }
static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; } }
