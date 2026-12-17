// PP (06/11/2026): monta Assets/PipaVerse/Cenas/Quarto.unity com SÓ o quarto do Prólogo, copiado da ReeloCity aberta:
// Jogo (com os mesmos recursos ligados), Jogador, CameraPrincipal, Sol, PosProcessamento e Interiores/Interior_prologo_adulto e
// _crianca (mesma posição no mundo), mais a luz/névoa/céu/reflexo da cidade (RenderSettings). A ReeloCity NÃO é alterada aqui.
// Põe a cena na lista da build logo depois da Abertura.
using System.Linq; using System.Text; using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
public static class Script {
  const string CAMINHO = "Assets/PipaVerse/Cenas/Quarto.unity";
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "editor em Play/compilando";
    var sb = new StringBuilder();
    var cidade = SceneManager.GetSceneByName("ReeloCity");
    if (!cidade.IsValid() || !cidade.isLoaded) return "ReeloCity não está aberta";
    SceneManager.SetActiveScene(cidade);
    // luz da cidade (vale para a cena ativa)
    bool fog = RenderSettings.fog; var fogMode = RenderSettings.fogMode; var fogColor = RenderSettings.fogColor; float fogDens = RenderSettings.fogDensity, fogIni = RenderSettings.fogStartDistance, fogFim = RenderSettings.fogEndDistance;
    var ambMode = RenderSettings.ambientMode; var ambCeu = RenderSettings.ambientSkyColor; var ambMeio = RenderSettings.ambientEquatorColor; var ambChao = RenderSettings.ambientGroundColor; float ambInt = RenderSettings.ambientIntensity; var ambLuz = RenderSettings.ambientLight;
    var sky = RenderSettings.skybox; var reflModo = RenderSettings.defaultReflectionMode; float reflInt = RenderSettings.reflectionIntensity; int reflRes = RenderSettings.defaultReflectionResolution, reflBounces = RenderSettings.reflectionBounces;
    var reflTex = RenderSettings.customReflectionTexture; var sombraSub = RenderSettings.subtractiveShadowColor; var solCidade = RenderSettings.sun;

    var raizes = cidade.GetRootGameObjects();
    GameObject Raiz(string n) => raizes.FirstOrDefault(g => g.name == n);
    var nova = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
    GameObject Copiar(GameObject o) {
      var c = Object.Instantiate(o); c.name = o.name; c.SetActive(o.activeSelf);
      c.transform.SetPositionAndRotation(o.transform.position, o.transform.rotation); c.transform.localScale = o.transform.localScale;
      SceneManager.MoveGameObjectToScene(c, nova); return c; }
    GameObject solNovo = null;
    foreach (var n in new[] { "Jogo", "Jogador", "CameraPrincipal", "Sol", "PosProcessamento" }) {
      var o = Raiz(n); if (o == null) { sb.AppendLine("FALTA " + n); continue; }
      var c = Copiar(o); if (n == "Sol") solNovo = c;
      sb.AppendLine($"{n}: copiado tag={c.tag} layer={c.layer} comps={string.Join(",", c.GetComponents<Component>().Select(x => x.GetType().Name))}");
    }
    var it = Raiz("Interiores");
    var raizInt = new GameObject("Interiores"); SceneManager.MoveGameObjectToScene(raizInt, nova);
    raizInt.transform.SetPositionAndRotation(it.transform.position, it.transform.rotation); raizInt.layer = it.layer;
    foreach (var id in new[] { "Interior_prologo_adulto", "Interior_prologo_crianca" }) {
      var s = it.transform.Find(id).gameObject;
      var c = Object.Instantiate(s, raizInt.transform); c.name = s.name;
      c.transform.SetPositionAndRotation(s.transform.position, s.transform.rotation); c.transform.localScale = s.transform.localScale;
      // o do adulto fica ligado: o jogador espera no chão dele enquanto a cena carrega (o EntrarSalaPrologo liga/desliga como antes)
      c.SetActive(id.EndsWith("adulto"));
      sb.AppendLine($"{id}: {c.GetComponentsInChildren<Renderer>(true).Length} renderers, {c.GetComponentsInChildren<Light>(true).Length} luzes, {c.GetComponentsInChildren<Collider>(true).Length} colisores, ativo={c.activeSelf} pos={c.transform.position}");
    }
    SceneManager.SetActiveScene(nova);
    RenderSettings.fog = fog; RenderSettings.fogMode = fogMode; RenderSettings.fogColor = fogColor; RenderSettings.fogDensity = fogDens; RenderSettings.fogStartDistance = fogIni; RenderSettings.fogEndDistance = fogFim;
    RenderSettings.ambientMode = ambMode; RenderSettings.ambientSkyColor = ambCeu; RenderSettings.ambientEquatorColor = ambMeio; RenderSettings.ambientGroundColor = ambChao; RenderSettings.ambientIntensity = ambInt; RenderSettings.ambientLight = ambLuz;
    RenderSettings.skybox = sky; RenderSettings.defaultReflectionMode = reflModo; RenderSettings.reflectionIntensity = reflInt; RenderSettings.defaultReflectionResolution = reflRes; RenderSettings.reflectionBounces = reflBounces;
    RenderSettings.customReflectionTexture = reflTex; RenderSettings.subtractiveShadowColor = sombraSub;
    if (solNovo != null) RenderSettings.sun = solNovo.GetComponent<Light>();
    sb.AppendLine($"luz: fog={fog} {fogMode} {fogIni}-{fogFim} amb={ambMode} {ambCeu}/{ambMeio}/{ambChao} céu={(sky ? sky.name : "-")} reflexo={reflModo} {reflInt} sol={(RenderSettings.sun ? RenderSettings.sun.name : "-")} (cidade: {(solCidade ? solCidade.name : "-")})");
    bool ok = EditorSceneManager.SaveScene(nova, CAMINHO);
    sb.AppendLine("salva=" + ok + " " + CAMINHO);
    SceneManager.SetActiveScene(cidade);
    EditorSceneManager.CloseScene(nova, true);
    // lista da build: Abertura, Quarto, (o resto como está)
    var lista = EditorBuildSettings.scenes.Where(c => c.path != CAMINHO).ToList();
    int ia = lista.FindIndex(c => c.path.EndsWith("/Abertura.unity"));
    lista.Insert(ia + 1, new EditorBuildSettingsScene(CAMINHO, true));
    EditorBuildSettings.scenes = lista.ToArray();
    AssetDatabase.SaveAssets();
    sb.AppendLine("build: " + string.Join(" | ", EditorBuildSettings.scenes.Select(c => c.path + (c.enabled ? "" : " (desligada)"))));
    // tamanho do que a cena puxa (texturas e malhas), por dono
    var deps = AssetDatabase.GetDependencies(CAMINHO, true);
    long tex = 0, mesh = 0; int nt = 0, nm = 0;
    foreach (var d in deps) { var t = AssetDatabase.GetMainAssetTypeAtPath(d); var fi = new System.IO.FileInfo(d); if (!fi.Exists) continue;
      if (typeof(Texture).IsAssignableFrom(t)) { tex += fi.Length; nt++; } else if (d.EndsWith(".fbx") || d.EndsWith(".glb") || d.EndsWith(".gltf") || d.EndsWith(".asset") && t == typeof(Mesh)) { mesh += fi.Length; nm++; } }
    sb.AppendLine($"dependências: {deps.Length} arquivos; texturas {nt} ({tex / 1048576} MB no disco), modelos {nm} ({mesh / 1048576} MB no disco)");
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-06/PP_quarto/criar_quarto.txt", sb.ToString());
    System.IO.File.WriteAllLines("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-06/PP_quarto/quarto_dependencias.txt", deps.OrderBy(x => x));
    return "ok " + sb.ToString().Replace("\n", " || ").Substring(0, 1500 < sb.Length ? 1500 : sb.Length);
  }
}
