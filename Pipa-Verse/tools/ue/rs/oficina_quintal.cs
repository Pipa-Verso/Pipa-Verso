using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using System.Linq;
// 16/10/2026 — Cap. 2: oficina improvisada no quintal do Digo (G125), aprovada no Blender (Quintal_Digo_APROVADO_2026-10-16.blend).
// O .glb vem em coordenadas do mundo do Blender; no Unity = (−x, z, −y), então a raiz gira 180° em Y (igual à fachada da G131).
// Raiz própria "Oficina_Quintal_G125" dentro do Bairro_Vila; rodar de novo troca a anterior.
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play: não mexe na cena";
  var vila = GameObject.Find("ReeloCityBairros").transform.Find("Bairro_Vila");
  var velha = vila.Find("Oficina_Quintal_G125"); if (velha) Object.DestroyImmediate(velha.gameObject);
  var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/Cenario/Casa/Oficina_Quintal_G125.glb");
  if (prefab == null) return "glb não importado";
  var raiz = (GameObject)PrefabUtility.InstantiatePrefab(prefab); raiz.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, 180, 0));
  PrefabUtility.UnpackPrefabInstance(raiz, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
  raiz.name = "Oficina_Quintal_G125"; raiz.transform.SetParent(vila, true);
  int col = 0, sem = 0;
  foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true))
  {
    var r = mf.GetComponent<Renderer>(); var tam = r.bounds.size;
    // miudezas da bancada, rabiolas e varal não colidem (o jogador não pode tropeçar em papel de seda)
    bool fino = Mathf.Max(tam.x, tam.y, tam.z) < 0.35f || mf.name.Contains("rabiola") || mf.name.Contains("varal");
    if (fino) { sem++; continue; }
    var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; col++;
  }
  var b = raiz.GetComponentsInChildren<Renderer>().Select(x => x.bounds).Aggregate((a, c) => { a.Encapsulate(c); return a; });
  var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(s); EditorSceneManager.SaveScene(s);
  return $"oficina na cena: {raiz.GetComponentsInChildren<MeshFilter>().Length} malhas, {col} com colisor, {sem} sem; caixa {b.min} {b.max}; cena salva";
} }
