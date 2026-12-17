using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
// 21/10/2026 T03 (Eduardo, print 36: "é pra TIRAR todos esses objetos com essa textura do chão, já temos o chão que eu quero"):
// APAGA da cena os 27 Vila_Mapa_ChaoIrregular/calcada_obj* e Rampas_LajeNova/Rampa_LN_Sul_CalcadaO/L (0 vértices),
// depois apaga as malhas Malhas_piso_calcada/Vila_*_calcada.asset que ficaram sem uso. Levantamento por raio antes: tools/agentes_21-10/T03_tirar_retangulos/
public static class Script { public static string Run() {
  var o = new System.Text.StringBuilder();
  string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  var cena = EditorSceneManager.GetActiveScene(); if (cena.name != "ReeloCity") return "cena ativa não é ReeloCity: " + cena.name;
  var apagar = new List<GameObject>();
  var pai = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Mapa_ChaoIrregular"); if (!pai) return "sem Vila_Mapa_ChaoIrregular";
  foreach (Transform t in pai.transform) if (t.name.StartsWith("calcada_obj")) apagar.Add(t.gameObject);
  foreach (var n in new[]{"ReeloCityBairros/Rampas_LajeNova/Rampa_LN_Sul_CalcadaO","ReeloCityBairros/Rampas_LajeNova/Rampa_LN_Sul_CalcadaL"}) { var g = GameObject.Find(n); if (g) apagar.Add(g); else o.AppendLine("não achei " + n); }
  if (apagar.Count != 29) return "esperava 29 objetos, achei " + apagar.Count + " — NADA apagado";
  foreach (var g in apagar) if (g.transform.childCount > 0) return "objeto com filhos, parei: " + P(g.transform);
  foreach (var g in apagar) { o.AppendLine("apagado: " + P(g.transform)); Object.DestroyImmediate(g); }
  // malhas sem uso
  var usadas = new HashSet<Mesh>();
  foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (mf.sharedMesh) usadas.Add(mf.sharedMesh);
  foreach (var mc in Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (mc.sharedMesh) usadas.Add(mc.sharedMesh);
  int am = 0, mantidas = 0;
  foreach (var guid in AssetDatabase.FindAssets("t:Mesh", new[]{"Assets/PipaVerse/Cenario/ReeloCity/Malhas_piso_calcada"})) {
    var ap = AssetDatabase.GUIDToAssetPath(guid); var nome = System.IO.Path.GetFileName(ap);
    if (!nome.StartsWith("Vila_") || !nome.EndsWith("_calcada.asset")) continue;
    var m = AssetDatabase.LoadAssetAtPath<Mesh>(ap);
    if (usadas.Contains(m)) { mantidas++; o.AppendLine("MANTIDA (em uso): " + ap); continue; }
    if (AssetDatabase.DeleteAsset(ap)) am++; else o.AppendLine("falhou apagar " + ap);
  }
  EditorSceneManager.MarkSceneDirty(cena); bool ok = EditorSceneManager.SaveScene(cena); AssetDatabase.SaveAssets();
  o.AppendLine("objetos apagados=" + apagar.Count + " malhas apagadas=" + am + " mantidas=" + mantidas + " cena salva=" + ok);
  o.AppendLine("restam calcada_obj: " + pai.transform.Cast<Transform>().Count(t => t.name.StartsWith("calcada_obj")) +
    " | restam com Rua_Calcada_Vila/Concrete044C: " + Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(r => r.sharedMaterials.Any(x => x && (x.name.Contains("Calcada_Vila") || (x.HasProperty("_BaseMap") && x.GetTexture("_BaseMap") && x.GetTexture("_BaseMap").name.Contains("Concrete044"))))));
  return o.ToString(); }}
