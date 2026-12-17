using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
// Casa do jogador (16/10/2026, aprovada no Blender): vira a sala "casa" do sistema de interiores (fora do mapa, no alto).
// Unity = (−x, z, −y) do Blender; origem = canto do piso do quarto. Entrada na garagem, perto do portão, olhando para dentro.
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play: não mexe na cena";
  var raiz = GameObject.Find("Interiores").transform;
  var velho = raiz.Find("Interior_casa"); if (velho != null) Object.DestroyImmediate(velho.gameObject);
  var sala = new GameObject("Interior_casa").transform; sala.SetParent(raiz, false); sala.position = new Vector3(-800, 300, -740);
  var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/Cenario/Casa/Casa_G129.glb");
  if (prefab == null) return "glb não importado";
  var cena = (GameObject)PrefabUtility.InstantiatePrefab(prefab); cena.name = "cena"; cena.transform.SetParent(sala, false);
  int n = 0;
  foreach (var mf in cena.GetComponentsInChildren<MeshFilter>(true)) { if (mf.sharedMesh == null) continue; var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; n++; }
  var e = new GameObject("entrada").transform; e.SetParent(sala, false); e.localPosition = new Vector3(3.5f, 0.02f, -1.8f); e.localRotation = Quaternion.LookRotation(Vector3.left);
  var p = new GameObject("porta").transform; p.SetParent(sala, false); p.localPosition = new Vector3(4.05f, 0f, -1.8f);   // portão (o Jogo cria o "sair" dele)
  void Luz(string nome, Vector3 pos, Color c, float i, float r) { var go = new GameObject(nome); go.transform.SetParent(sala, false); go.transform.localPosition = pos; var li = go.AddComponent<Light>(); li.type = LightType.Point; li.color = c; li.intensity = i; li.range = r; li.shadows = LightShadows.Soft; }
  Luz("luz_quarto", new Vector3(-1.6f, 2.05f, -1.8f), new Color(1f, 0.93f, 0.8f), 0.7f, 5f);
  Luz("luz_garagem", new Vector3(2.25f, 2.4f, -1.8f), new Color(0.95f, 0.98f, 1f), 1.2f, 7f);
  sala.gameObject.SetActive(false);
  var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
  EditorSceneManager.MarkSceneDirty(s); EditorSceneManager.SaveScene(s);
  return $"sala casa ok: {n} colisores; cena salva"; } }
