// P02: reimporta (ForceUpdate) as cenas acertadas no texto e confere o material dos caixotes abrindo o Perto_13_1 aditivo
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  string[] cenas = { "Assets/PipaVerse/Gerado/Cidade/Setores/Perto_13_1.unity", "Assets/PipaVerse/Gerado/Cidade/Setores/Medio_6_0.unity", "Assets/PipaVerse/Cenas/ReeloCity.unity" };
  foreach (var c in cenas) AssetDatabase.ImportAsset(c, ImportAssetOptions.ForceUpdate);
  var s = EditorSceneManager.OpenScene(cenas[0], OpenSceneMode.Additive); string r = "";
  foreach (var go in s.GetRootGameObjects()) foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(true)) if (mr.name.StartsWith("Skate_ledge")) r += mr.name + "=" + string.Join("/", mr.sharedMaterials.Select(m => m ? m.name : "null")) + "; ";
  EditorSceneManager.CloseScene(s, true); return "reimport ok | " + r; } }
