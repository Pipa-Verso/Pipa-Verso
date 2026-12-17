using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
// Prólogo (15/10/2026): os quartos aprovados viram duas salas do sistema de interiores (fora do mapa, no alto).
// Unity = (−x, z, −y) do Blender; a origem da sala é o canto do piso do quarto no Blender.
public static class Script {
  static Transform Sala(Transform raiz, string id, Vector3 pos, string glb, Vector3 entrada, Vector3 olhar, (Vector3 p, Color c, float i, float r, LightType t, Vector3 dir)[] luzes) {
    var velho = raiz.Find("Interior_" + id); if (velho != null) Object.DestroyImmediate(velho.gameObject);
    var sala = new GameObject("Interior_" + id).transform; sala.SetParent(raiz, false); sala.position = pos;
    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(glb);
    var cena = (GameObject)PrefabUtility.InstantiatePrefab(prefab); cena.name = "cena"; cena.transform.SetParent(sala, false);
    int n = 0;
    foreach (var mf in cena.GetComponentsInChildren<MeshFilter>(true)) { if (mf.sharedMesh == null) continue; var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; n++; }
    var e = new GameObject("entrada").transform; e.SetParent(sala, false); e.localPosition = entrada; e.localRotation = Quaternion.LookRotation(olhar.normalized);
    int k = 0;
    foreach (var l in luzes) { var go = new GameObject("luz" + (k++)); go.transform.SetParent(sala, false); go.transform.localPosition = l.p; var li = go.AddComponent<Light>(); li.type = l.t; li.color = l.c; li.intensity = l.i; li.range = l.r; li.shadows = LightShadows.Soft; if (l.t == LightType.Spot) { li.spotAngle = 80; go.transform.localRotation = Quaternion.LookRotation(l.dir); } }
    sala.gameObject.SetActive(false);
    return sala;
  }
  public static string Run() {
    var raiz = GameObject.Find("Interiores").transform;
    var a = Sala(raiz, "prologo_adulto", new Vector3(-800, 300, -800), "Assets/PipaVerse/Cenario/Prologo/Quarto_Adulto.glb",
      new Vector3(-1.5f, 0.02f, -0.9f), new Vector3(0.55f, 0, -0.85f),
      new[] { (new Vector3(-1.7f, 1.95f, -1.9f), new Color(1f, 0.78f, 0.55f), 1.1f, 6f, LightType.Point, Vector3.zero),
              (new Vector3(-1.9f, 1.2f, -3.3f), new Color(0.6f, 0.75f, 1f), 0.6f, 2.5f, LightType.Point, Vector3.zero),
              (new Vector3(-1.75f, 1.6f, -3.75f), new Color(1f, 0.6f, 0.35f), 2.2f, 7f, LightType.Spot, new Vector3(0, -0.25f, 1f)) });
    var c = Sala(raiz, "prologo_crianca", new Vector3(-800, 300, -780), "Assets/PipaVerse/Cenario/Prologo/Quarto_Crianca.glb",
      new Vector3(-1.2f, 0.02f, -1.4f), new Vector3(0.65f, 0, -1.9f),
      new[] { (new Vector3(-1.6f, 1.75f, -1.8f), new Color(1f, 0.93f, 0.8f), 0.9f, 6f, LightType.Point, Vector3.zero),
              (new Vector3(-1.6f, 1.6f, -3.55f), new Color(1f, 0.97f, 0.9f), 3.0f, 7f, LightType.Spot, new Vector3(0, -0.3f, 1f)) });
    var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    EditorSceneManager.MarkSceneDirty(s); EditorSceneManager.SaveScene(s);
    return $"salas ok: {a.name} colisores {a.GetComponentsInChildren<MeshCollider>(true).Length}, {c.name} colisores {c.GetComponentsInChildren<MeshCollider>(true).Length}; cena salva";
  } }
