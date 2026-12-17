// Validação do SDK próprio: avatar montado pelo MontadorAvatar (catálogo local) ao lado de um Genies com a MESMA ficha.
// Ficha em tools/ue/catalogo_ficha.txt (vazia = base + todas as peças de teste do catálogo). Foto em tools/ue/catalogo_validar_rosto.png
using UnityEngine; using UnityEditor; using System; using System.Linq; using System.Reflection; using System.Collections.Generic; using Cysharp.Threading.Tasks; using Genies.Sdk; using PipaVerse.AvatarProprio;
public static class Script {
  static double t0; static PipaVerse.CameraRig rig; static PipaVerse.Jogador j; static float yaw, facing0; static GameObject nosso; static ManagedAvatar genies; static Transform jogador;
  public static string Run() { if (!Application.isPlaying) return "fora";
    var arq = "D:/Pipa Verse/Pipa-Verse/tools/ue/catalogo_ficha.txt";
    var ficha = System.IO.File.Exists(arq) ? System.IO.File.ReadAllText(arq).Trim() : "";
    var cat = CatalogoAvatar.Instancia;
    if (string.IsNullOrEmpty(ficha)) {
      var ids = cat.entradas.Where(e => e.tipo != TipoPeca.Base).Select(e => e.id).Prepend("AvatarEyes/recmDYzqDfy87Fwx").Prepend("AvatarBase/recmDqoKYpEG1TQV");
      ficha = "{\"JsonVersion\":\"2-0-0\",\"equippedAssetIds\":[" + string.Join(",", ids.Select(x => "\"" + x + "\"")) + "],\"colors\":{},\"bodyAttributes\":{},\"equippedTattooIds\":{}}";
    }
    foreach (var n in new[] { "Validar_Nosso", "Validar_Genies" }) { var g = GameObject.Find(n); if (g) UnityEngine.Object.Destroy(g); }
    var faltam = new List<string>();
    nosso = MontadorAvatar.Montar(ficha, "Validar_Nosso", faltam);
    j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
    var jogo = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
    rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo) as PipaVerse.CameraRig;
    jogador = j.transform;
    var sol = RenderSettings.sun ? RenderSettings.sun.transform.forward : Vector3.forward; sol.y = 0; sol.Normalize();
    facing0 = Mathf.Atan2(-sol.x, sol.z); var f = PipaVerse.Tri.Frente(facing0); yaw = Mathf.Atan2(f.x, -f.z);
    Carregar(ficha).Forget();
    return "nosso=" + (nosso != null) + " renderers=" + (nosso ? nosso.GetComponentsInChildren<SkinnedMeshRenderer>().Length : 0) + " faltam=" + string.Join(",", faltam) + " | " + ficha;
  }
  static async UniTaskVoid Carregar(string ficha) {
    genies = await AvatarSdk.LoadAvatarAsync(new LoadAvatarOptions.ByDefinition { DefinitionToLoad = ficha, AvatarName = "Validar_Genies", TargetLods = new[] { AvatarLods.High } });
    genies.Root.name = "Validar_Genies";
    float t = 0; while (t < 3) { await UniTask.Yield(); t += Time.unscaledDeltaTime; }   // monta todas as peças
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T;
  }
  static void T() {
    rig.yaw = yaw; rig.distancia = 1.1f; rig.pitch = 0.02f; j.facing = facing0 + Mathf.PI;
    var cam = Camera.main.transform; var frente = -cam.forward; frente.y = 0;
    var rot = Quaternion.LookRotation(frente.normalized);
    if (nosso) nosso.transform.SetPositionAndRotation(jogador.position + cam.right * 0.32f, rot);
    if (genies?.Root) genies.Root.transform.SetPositionAndRotation(jogador.position - cam.right * 0.32f, rot);
    if (EditorApplication.timeSinceStartup - t0 < 2.0) return; EditorApplication.update -= T;
    ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/tools/ue/catalogo_validar_rosto.png", 1);
  }
}
