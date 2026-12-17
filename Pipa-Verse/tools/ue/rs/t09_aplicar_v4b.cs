// T09 v4b (21/10/2026): troca só o Campao_Macro.png pelo macro v3 com o tom médio igualado aos canteiros vizinhos (G/R +9%);
// mesmo arquivo/GUID e mesma importação (1024, linear, streaming). Termina com SaveScene.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: em Play/compilando";
  const string T = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T09_grama_praca/";
  const string A = "Assets/PipaVerse/Cenario/ReeloCity/Texturas/GramaCampao/Campao_Macro.png";
  var raiz = Application.dataPath.Substring(0, Application.dataPath.Length - 6);
  var go = GameObject.Find("ReeloCityBairros/Bairro_Praca/Campao_grama_terra"); if (!go) return "ERRO: campão não achado";
  File.Copy(T + "v3/Campao_Macro_v3.png", raiz + A, true);
  AssetDatabase.ImportAsset(A, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
  var ti = (TextureImporter)AssetImporter.GetAtPath(A); var t = AssetDatabase.LoadAssetAtPath<Texture2D>(A);
  var mat = go.GetComponent<MeshRenderer>().sharedMaterial;
  EditorSceneManager.MarkSceneDirty(go.scene); bool salvou = EditorSceneManager.SaveScene(go.scene);
  return $"macro {t.width} {t.format} sRGB={ti.sRGBTexture} streaming={ti.streamingMipmaps}; material usa={(mat.GetTexture("_DetailAlbedoMap") == t)}; cena salva={salvou}";
}}
