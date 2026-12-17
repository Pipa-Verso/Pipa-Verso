// [07/10/2026] Z-fighting pontual depois da revisão: grama do Campão 3 cm abaixo do piso da praça (grama abaixo do calçamento, como
// na rua), faixa de pedestres do Parque 1,2 cm acima da rua antiga. Registra em zfight_desfazer.json.
using UnityEngine; using UnityEditor; using System.Linq; using Newtonsoft.Json.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var arq = "D:/Pipa Verse/Pipa-Verse/tools/malha/unity/zfight_desfazer.json"; var D = JObject.Parse(System.IO.File.ReadAllText(arq)); var s = "";
  foreach (var (cam, dy) in new[] { ("ReeloCityBairros/Bairro_Praca/Campao_grama_terra", 0.06f) }) {
    var t = GameObject.Find(cam)?.transform; if (!t) { s += "sem " + cam + "; "; continue; }
    t.position += Vector3.up * dy; D[cam] = ((float?)D[cam] ?? 0f) + dy; s += $"{t.name} {dy:+0.000;-0.000}; "; }
  System.IO.File.WriteAllText(arq, D.ToString()); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
  return s; } }
