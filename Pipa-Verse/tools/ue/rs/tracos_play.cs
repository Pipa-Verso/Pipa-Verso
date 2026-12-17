// 16/10/2026: em Play, com a criação aberta numa sub-aba de traços: (1) o que o mouse acerta em cima de cada controle
// deslizante; (2) muda o valor do 1º controle e mede os ossos no quadro seguinte (o Animator pode desfazer).
using System.Collections.Generic; using System.Linq; using UnityEngine; using UnityEngine.UI; using UnityEngine.EventSystems; using UnityEditor;
public static class Script {
  const string Arq = "Temp/tracos_play.txt";
  static Slider alvo; static Dictionary<Transform, Vector3> antes; static string parte1; static int quadros;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    if (System.IO.File.Exists(Arq)) { var r = System.IO.File.ReadAllText(Arq); System.IO.File.Delete(Arq); return r; }
    var sls = Object.FindObjectsByType<Slider>(FindObjectsSortMode.None).Where(s => s.name == "deslizante" && s.isActiveAndEnabled).ToList();
    var sb = new System.Text.StringBuilder($"controles={sls.Count} eventSystem={(EventSystem.current != null ? EventSystem.current.name : "NENHUM")} interagivel={sls.All(s => s.interactable)} | ");
    if (sls.Count == 0) return sb.ToString();
    foreach (var s in sls.Take(2)) {
      var cv = s.GetComponentInParent<Canvas>().rootCanvas; var cam = cv.renderMode == RenderMode.ScreenSpaceOverlay ? null : cv.worldCamera;
      var p = RectTransformUtility.WorldToScreenPoint(cam, ((RectTransform)s.handleRect).position);
      var ped = new PointerEventData(EventSystem.current) { position = p }; var res = new List<RaycastResult>();
      EventSystem.current.RaycastAll(ped, res);
      sb.Append($"{s.transform.parent.name} tela={p} acerta=[{string.Join(" > ", res.Take(4).Select(x => x.gameObject.name + "(" + x.module.GetType().Name + ")"))}]; ");
      var cg = s.GetComponentsInParent<CanvasGroup>().Where(g => !g.interactable || !g.blocksRaycasts).Select(g => g.name); sb.Append("grupos bloqueando=" + string.Join(",", cg) + "; ");
    }
    alvo = sls[0];
    var anim = Object.FindObjectsByType<PipaVerse.AvatarProprio.AvatarMontado>(FindObjectsSortMode.None);
    sb.Append($"avatares montados={anim.Length} ");
    antes = new Dictionary<Transform, Vector3>();
    foreach (var a in anim) foreach (var t in a.GetComponentsInChildren<Transform>()) antes[t] = t.localScale + t.localPosition * 10f;
    alvo.value = 1f;
    int mudouJa = antes.Count(kv => kv.Key && (kv.Key.localScale + kv.Key.localPosition * 10f - kv.Value).magnitude > 0.005f);
    parte1 = sb.ToString() + $"| valor={alvo.value} ossos mudados logo após={mudouJa}";
    quadros = 0; EditorApplication.update -= T; EditorApplication.update += T;
    return parte1 + " — rode de novo";
  }
  static void T() {
    if (++quadros < 30) return; EditorApplication.update -= T;
    int mudou = antes.Count(kv => kv.Key && (kv.Key.localScale + kv.Key.localPosition * 10f - kv.Value).magnitude > 0.005f);
    var nomes = antes.Where(kv => kv.Key && (kv.Key.localScale + kv.Key.localPosition * 10f - kv.Value).magnitude > 0.005f).Take(5).Select(kv => kv.Key.name);
    alvo.value = 0f;
    System.IO.File.WriteAllText(Arq, parte1 + $" | depois de 30 atualizações: ossos mudados={mudou} [{string.Join(",", nomes)}]");
  }
}
