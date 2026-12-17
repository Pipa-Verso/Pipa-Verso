// 06/12/2026: build mínima para provar o chão bege (TerrenoMistura com UsePass Lit) x shader corrigido. Só na cópia; apagar depois.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
public static class TesteChao {
  public static void Gerar() {
    var cena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    var antigo = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Agua/TerrenoMistura.mat");
    var novo = new Material(antigo) { name = "TesteTerrenoNovo" }; novo.shader = Shader.Find("PipaVerse/TesteTerrenoNovo");
    AssetDatabase.CreateAsset(novo, "Assets/_TesteChao/TesteTerrenoNovo.mat");
    Debug.Log("[TesteChao] antigo=" + antigo.shader.name + " novo=" + novo.shader.name);
    for (int i = 0; i < 2; i++) {
      var q = GameObject.CreatePrimitive(PrimitiveType.Quad); q.name = i == 0 ? "ANTIGO_esquerda" : "NOVO_direita";
      Object.DestroyImmediate(q.GetComponent<Collider>());
      q.transform.position = new Vector3(-100 + (i == 0 ? -6 : 6), 0, -300); q.transform.rotation = Quaternion.Euler(90, 0, 0); q.transform.localScale = new Vector3(11, 11, 1);
      q.GetComponent<MeshRenderer>().sharedMaterial = i == 0 ? antigo : novo;
    }
    var cam = new GameObject("Camera").AddComponent<Camera>(); cam.tag = "MainCamera";
    cam.transform.position = new Vector3(-100, 14, -309); cam.transform.LookAt(new Vector3(-100, 0, -300)); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.magenta;
    var luz = new GameObject("Sol").AddComponent<Light>(); luz.type = LightType.Directional; luz.intensity = 1.2f; luz.transform.rotation = Quaternion.Euler(50, 30, 0);
    RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 60; RenderSettings.fogEndDistance = 400; RenderSettings.fogColor = new Color(0.85f, 0.8f, 0.7f);
    EditorSceneManager.SaveScene(cena, "Assets/_TesteChao/TesteChao.unity");
    var aa = UnityEditor.AddressableAssets.AddressableAssetSettingsDefaultObject.Settings; var antes = aa.BuildAddressablesWithPlayerBuild;
    aa.BuildAddressablesWithPlayerBuild = UnityEditor.AddressableAssets.Settings.AddressableAssetSettings.PlayerBuildOption.DoNotBuildWithPlayer;
    var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/_TesteChao/TesteChao.unity" }, locationPathName = "D:/Pipa Verse/PipaVerse-Web/Build/TesteChao/TesteChao.exe", target = BuildTarget.StandaloneWindows64, options = BuildOptions.None });
    aa.BuildAddressablesWithPlayerBuild = antes;
    Debug.Log("[TesteChao] build " + r.summary.result + " " + r.summary.totalErrors + " erros");
  }
}
