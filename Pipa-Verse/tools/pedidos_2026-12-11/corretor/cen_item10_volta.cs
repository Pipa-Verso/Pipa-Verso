// Pedido 11/12 item 10 (CORRETOR, 2ª volta): o vidro escuro opaco da 1ª volta (Vidro_vitrine_escuro_2026-12-11) nas Vitrines_vidro quebrava
// o InterioresPredios: perto da porta a vitrine "abre" com o material original para ver a loja por dentro, longe ela "fecha" com o
// Vidro_vitrine opaco da fachada — com o escuro, de perto aparecia o vidro claro e de média distância (cópias _medio) o escuro, e na porta
// não se via mais dentro. As linhas que piscavam eram da malha do vidro (corrigida em Malhas/VidroVitrine_2026-12-11, fica). Volta o
// material original (Vidro_vitrine_transp) nas Vitrines_vidro e apaga o material escuro (substituído = apagado). ARG = APLICAR
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq;
public static class Script { public static string Run() {
  const string E = "Assets/PipaVerse/Cenario/ReeloCity/Materiais/Vidro_vitrine_escuro_2026-12-11.mat";
  var tr = AssetDatabase.FindAssets("Vidro_vitrine_transp t:Material").Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<Material>).FirstOrDefault(m => m && m.name == "Vidro_vitrine_transp"); if (!tr) return "sem Vidro_vitrine_transp";
  var rs = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(r => r.sharedMaterials.Any(m => m && m.name == "Vidro_vitrine_escuro_2026-12-11")).ToList();
  if ("@ARG@" != "APLICAR") return $"renderizadores com o escuro: {rs.Count} ({string.Join(", ", rs.Select(r => r.name))})";
  foreach (var r in rs) { var a = r.sharedMaterials; for (int i = 0; i < a.Length; i++) if (a[i] && a[i].name == "Vidro_vitrine_escuro_2026-12-11") a[i] = tr; r.sharedMaterials = a; EditorUtility.SetDirty(r); }
  if (rs.Count > 0) EditorSceneManager.MarkSceneDirty(rs[0].gameObject.scene);
  bool ap = AssetDatabase.DeleteAsset(E); return $"voltou o Vidro_vitrine_transp em {rs.Count}; material escuro apagado={ap}"; } }
