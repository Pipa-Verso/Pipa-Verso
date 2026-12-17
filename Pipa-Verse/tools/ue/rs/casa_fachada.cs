using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using System.Linq;
// 16/10/2026: fachada nova da G131 (aprovada no Blender: tijolo, pedras, telhas, portão da garagem). As peças antigas da G131
// são renomeadas "ANTIGA_…" e desligadas (não apagadas); as novas entram direto em Vila_Casas com o nome Casa_G131_…
// O .glb vem em coordenadas do mundo do Blender; no Unity = (−x, z, −y), então a raiz gira 180° em Y para dar (x, z, y).
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play: não mexe na cena";
  var casas = GameObject.Find("ReeloCityBairros").transform.Find("Bairro_Vila/Vila_Casas");
  int antigas = 0, novas = 0;
  foreach (Transform t in casas.Cast<Transform>().ToList())
  {
    if (t.name.StartsWith("ANTIGA_") || t.name.StartsWith("NOVA_")) { if (t.name.StartsWith("NOVA_")) Object.DestroyImmediate(t.gameObject); continue; }
    if (t.name.Contains("G131")) { t.name = "ANTIGA_" + t.name; t.gameObject.SetActive(false); antigas++; }
  }
  var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/Cenario/Casa/Fachada_G131.glb");
  if (prefab == null) return "glb não importado";
  var raiz = (GameObject)PrefabUtility.InstantiatePrefab(prefab); raiz.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, 180, 0));
  PrefabUtility.UnpackPrefabInstance(raiz, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
  foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true).ToList())
  {
    var t = mf.transform; t.SetParent(casas, true);
    if (!t.name.StartsWith("Casa_G131") && !t.name.Contains("G131")) t.name = "Casa_G131_" + t.name;
    t.gameObject.isStatic = false;
    var mc = t.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; novas++;
  }
  Object.DestroyImmediate(raiz);
  var porta = casas.Cast<Transform>().FirstOrDefault(t => t.name == "Casa_G131_Porta_03" && t.gameObject.activeSelf);
  var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(s); EditorSceneManager.SaveScene(s);
  return $"antigas desligadas {antigas}; novas {novas}; Porta_03 nova em {(porta ? porta.GetComponent<Renderer>().bounds.center.ToString() : "?")}; cena salva";
} }
