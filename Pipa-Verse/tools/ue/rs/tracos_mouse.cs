// 16/10/2026: simula o mouse nos controles da criação como o EventSystem faria: raycast no ponto da tela, clique/arraste no
// objeto acertado (sobe pela hierarquia). Confere o valor do controle, o atributo do avatar e o botão "+".
using System.Collections.Generic; using System.Linq; using System.Reflection; using UnityEngine; using UnityEngine.UI; using UnityEngine.EventSystems;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var c = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(x => x.GetType().Name == "CriacaoGenies");
  var av = (PipaVerse.Avatares.AvatarJogador)c.GetType().GetField("avatar", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(c);
  var m = av.Montado;
  var sls = Object.FindObjectsByType<Slider>(FindObjectsSortMode.None).Where(s => s.name == "deslizante" && s.isActiveAndEnabled).OrderBy(s => -s.transform.position.y).ToList();
  var sb = new System.Text.StringBuilder($"controles={sls.Count} | ");
  var es = EventSystem.current;
  GameObject Acerta(Vector2 p) { var ped = new PointerEventData(es) { position = p }; var r = new List<RaycastResult>(); es.RaycastAll(ped, r); return r.Count > 0 ? r[0].gameObject : null; }
  foreach (var s in sls.Take(3)) {
    var id = s.transform.parent.name.Replace("traco_", "");
    var rt = (RectTransform)s.transform; var cv = s.GetComponentInParent<Canvas>().rootCanvas; var cam = cv.renderMode == RenderMode.ScreenSpaceOverlay ? null : cv.worldCamera;
    var cantos = new Vector3[4]; rt.GetWorldCorners(cantos);
    var dir = RectTransformUtility.WorldToScreenPoint(cam, Vector3.Lerp(cantos[0], cantos[3], 0.9f) + (cantos[1] - cantos[0]) * 0.5f);   // 90% para a direita, no meio da altura
    var alvo = Acerta(dir);
    var ped = new PointerEventData(es) { position = dir, button = PointerEventData.InputButton.Left, pressPosition = dir, pointerPressRaycast = new RaycastResult { gameObject = alvo, screenPosition = dir } };
    var quem = ExecuteEvents.ExecuteHierarchy(alvo, ped, ExecuteEvents.pointerDownHandler);
    ExecuteEvents.ExecuteHierarchy(alvo, ped, ExecuteEvents.pointerUpHandler);
    m.atributos.TryGetValue(id, out var vAtr);
    sb.Append($"{id}: clique em '{(alvo ? alvo.name : "nada")}' tratado por '{(quem ? quem.name : "ninguém")}' valor={s.value:F2} atributo={vAtr:F2}; ");
  }
  // botão "+" do primeiro
  var s0 = sls[0]; var mais = s0.transform.parent.Find("mais").GetComponent<Button>(); float antes = s0.value; s0.value = 0f; mais.onClick.Invoke(); float depois = s0.value;
  var menos = s0.transform.parent.Find("menos").GetComponent<Button>(); menos.onClick.Invoke(); menos.onClick.Invoke(); float depois2 = s0.value;
  sb.Append($"| botão + de 0 → {depois:F2}; dois − → {depois2:F2}");
  return sb.ToString(); } }
