// T07 v2: refaz o NavMesh da NavMeshSurface "Navegacao_PracaVento" da cena (volume dela cobre casas novas) e salva no MESMO arquivo + cena
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var g = GameObject.Find("Navegacao_PracaVento"); var s = g.GetComponent<Unity.AI.Navigation.NavMeshSurface>(); var cena = g.scene;
  if (cena.isDirty) return "ERRO: cena suja ao entrar";
  var cam = AssetDatabase.GetAssetPath(s.navMeshData);
  System.IO.File.Copy(cam, "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T07_quadra_vazia/v2/antes/" + System.IO.Path.GetFileName(cam), true);
  var mor = GameObject.Find("Moradores"); bool estava = mor != null && mor.activeSelf; if (mor != null) mor.SetActive(false);
  Physics.SyncTransforms(); var t0 = System.Diagnostics.Stopwatch.StartNew();
  try { s.BuildNavMesh(); } finally { if (mor != null) mor.SetActive(estava); }
  var novo = s.navMeshData; novo.name = System.IO.Path.GetFileNameWithoutExtension(cam);
  AssetDatabase.DeleteAsset(cam); AssetDatabase.CreateAsset(novo, cam); AssetDatabase.SaveAssets();
  s.navMeshData = AssetDatabase.LoadAssetAtPath<UnityEngine.AI.NavMeshData>(cam); s.RemoveData(); s.AddData();
  EditorSceneManager.MarkSceneDirty(cena); bool ok = EditorSceneManager.SaveScene(cena);
  int u115 = System.Text.RegularExpressions.Regex.Matches(System.IO.File.ReadAllText(System.IO.Path.GetFullPath(cena.path)), @"--- !u!115 ").Count;
  return $"Navegacao_PracaVento: {t0.Elapsed.TotalSeconds:F0}s salvo={ok} asset={cam} !u!115={u115}";
} }
