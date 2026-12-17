// 16/10/2026: por que o corpo do avatar não aparece na prévia da criação (só a mochila): renderizadores, camadas e câmeras.
using System.Linq; using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var c = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(x => x.GetType().Name == "CriacaoGenies");
  var av = (PipaVerse.Avatares.AvatarJogador)c.GetType().GetField("avatar", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(c);
  var sb = new System.Text.StringBuilder($"raiz={(av.Raiz ? av.Raiz.name : "-")} ativa={(av.Raiz ? av.Raiz.gameObject.activeInHierarchy : false)} montado={(av.Montado ? av.Montado.name : "-")} | ");
  var raiz = av.Montado ? av.Montado.transform : av.Raiz;
  foreach (var r in raiz.GetComponentsInChildren<Renderer>(true).Take(14)) {
    var smr = r as SkinnedMeshRenderer;
    sb.Append($"{r.name}: lig={r.enabled} ativo={r.gameObject.activeInHierarchy} cam={LayerMask.LayerToName(r.gameObject.layer)} mesh={(smr ? (smr.sharedMesh ? smr.sharedMesh.vertexCount.ToString() : "NULO") : "-")} mat={(r.sharedMaterial ? r.sharedMaterial.shader.name : "NULO")} bounds={r.bounds.size.magnitude:F2}; ");
  }
  sb.Append("| mochila: ");
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.name.ToLower().Contains("mochila") || r.name.ToLower().Contains("backpack")).Take(3)) sb.Append($"{r.name} pai={r.transform.parent?.name} cam={LayerMask.LayerToName(r.gameObject.layer)}; ");
  sb.Append("| câmeras: ");
  foreach (var cam in Camera.allCameras) sb.Append($"{cam.name} mask={cam.cullingMask} prof={cam.depth} alvo={(cam.targetTexture ? cam.targetTexture.name : "tela")}; ");
  return sb.ToString(); } }
