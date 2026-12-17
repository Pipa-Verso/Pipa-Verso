// 21/10/2026 T26 (calçadas mal feitas): APAGA o piso antigo Bairro_LajeNova/Patio_Festival_Piso — o R1 só recortou a pegada da rua
// nova e sobraram 2 cunhas soltas (80 m² e 65 m², 12–16 cm abaixo da calçada do R1, faixa de terra entre elas). Padrão: apagar o antigo
// inteiro; a calçada contínua com guia do R1 fica. Apaga também a malha órfã. Backup: tools/agentes_21-10/T26_calcadas_malfeitas/antes/
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: em Play/compilando";
  var go = GameObject.Find("ReeloCityBairros/Bairro_LajeNova/Patio_Festival_Piso"); if (!go) return "ERRO: objeto não achado";
  var mesh = go.GetComponent<MeshFilter>().sharedMesh; string ap = AssetDatabase.GetAssetPath(mesh); var cena = go.scene; var sb = new StringBuilder();
  var B = go.GetComponent<Renderer>().bounds;
  sb.Append($"apagado {go.name} mesh={mesh.name} ({ap}) caixa={B.min.ToString("F2")}..{B.max.ToString("F2")}; ");
  Object.DestroyImmediate(go); Physics.SyncTransforms();
  int outros = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(f => f.sharedMesh == mesh) + Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(c => c.sharedMesh == mesh);
  if (outros == 0 && ap.StartsWith("Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/LN_R1/")) sb.Append("malha apagada=" + AssetDatabase.DeleteAsset(ap) + "; "); else sb.Append($"malha mantida (outros usos={outros}); ");
  EditorSceneManager.MarkSceneDirty(cena); sb.Append("salva=" + EditorSceneManager.SaveScene(cena));
  return sb.ToString(); } }
