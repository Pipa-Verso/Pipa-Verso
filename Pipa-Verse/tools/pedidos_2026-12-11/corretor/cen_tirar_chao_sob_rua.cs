// Pedido 11/12 item 8 (CQ): apaga Chao_LN_sob_rua_Q2_4 (nasceu de uma hipótese de buraco no chão que as medições negaram: c_buraco_chao 0,
// c_descoberto sem falta; a causa das abas era a própria malha LN_R1_Q2_4) e o asset da malha dele. Salva a cena.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
  var g = GameObject.Find("ReeloCityBairros/Bairro_LajeNova/Chao_LN_sob_rua_Q2_4"); string r = "";
  if (g) { var sc = g.scene; Object.DestroyImmediate(g); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc); r += "objeto apagado e cena salva; "; } else r += "objeto não achado; ";
  const string A = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/Chao_LN_sob_rua_Q2_4_2026-12-11.asset";
  r += AssetDatabase.DeleteAsset(A) ? "asset apagado" : "asset não achado";
  return r; } }
