// 06/12/2026 — calçadas do Centro: LEI "colisão = a mesma malha do visual". As quadras 4 e 22 do Centro tinham como colisor uma
// cópia velha de face dupla (Colisao_T14/FaceDupla, *_T14dupla) que NÃO tem o tampo/guia que voltaram nem o tampo novo do buraco
// da 22. Aqui o MeshCollider delas passa a usar a MESMA malha do MeshFilter (como as outras 19 calçadas do Centro).
// Modo em tools/pedidos_2026-12-06/calcadas_centro/modo_colisor.txt: "simular" (só lista) | "aplicar" (troca e salva a cena).
// Fora do Play; exige a trava tools/.trava_unity com "calcadas centro". Log: colisor_log.txt (malha de antes de cada um = desfazer).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using System.IO; using System.Text;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var R = "D:/Pipa Verse/Pipa-Verse/tools/"; var D = R + "pedidos_2026-12-06/calcadas_centro/";
  if (!File.Exists(R + ".trava_unity/dono.txt") || !File.ReadAllText(R + ".trava_unity/dono.txt").Contains("calcadas centro")) return "RECUSADO: trava";
  string modo = File.Exists(D + "modo_colisor.txt") ? File.ReadAllText(D + "modo_colisor.txt").Trim() : "simular";
  var cena = SceneManager.GetActiveScene();
  if (!cena.path.EndsWith("Cenas/ReeloCity.unity")) {
    if (EditorSceneManager.GetActiveScene().isDirty) return "ERRO: cena ativa suja (" + cena.path + ")";
    cena = EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Single);
  }
  var sb = new StringBuilder(); sb.AppendLine("modo " + modo + " " + System.DateTime.Now.ToString("dd/MM HH:mm:ss") + " cena " + cena.path);
  int trocados = 0, achados = 0;
  foreach (var raiz in cena.GetRootGameObjects()) {
    if (raiz.name != "ReeloCityBairros") continue;
    var bc = raiz.transform.Find("Bairro_Centro"); if (bc == null) { sb.AppendLine("sem Bairro_Centro"); continue; }
    foreach (var nome in new[] { "Calcada_quadra_4", "Calcada_quadra_22" }) {
      var t = bc.Find(nome); if (t == null) { sb.AppendLine("NÃO ACHADO " + nome); continue; }
      var mf = t.GetComponent<MeshFilter>(); var mc = t.GetComponent<MeshCollider>();
      if (mf == null || mc == null) { sb.AppendLine("sem MeshFilter/MeshCollider " + nome); continue; }
      achados++;
      sb.AppendLine("ACHADO " + nome + ": visual=" + AssetDatabase.GetAssetPath(mf.sharedMesh) + "#" + mf.sharedMesh.name +
                    " | colisor ANTES=" + (mc.sharedMesh ? AssetDatabase.GetAssetPath(mc.sharedMesh) + "#" + mc.sharedMesh.name : "null") + " convex=" + mc.convex);
      if (modo == "aplicar" && mc.sharedMesh != mf.sharedMesh) { mc.sharedMesh = mf.sharedMesh; EditorUtility.SetDirty(mc); trocados++; sb.AppendLine("  -> colisor = visual"); }
    }
  }
  if (modo == "aplicar" && trocados > 0) { EditorSceneManager.MarkSceneDirty(cena); bool ok = EditorSceneManager.SaveScene(cena); sb.AppendLine("cena salva: " + ok); }
  sb.AppendLine("achados " + achados + " trocados " + trocados);
  File.AppendAllText(D + "colisor_log.txt", sb.ToString());
  return sb.ToString();
} }
