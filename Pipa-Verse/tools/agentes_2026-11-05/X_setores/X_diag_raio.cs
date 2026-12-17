// agente X: em Play, células ao longo da linha jogador→Centro: perto?, versão distante ligada/visível, tri, distância
using System.Linq; using System.Text; using UnityEngine; using PipaVerse.Mundo;
public static class Script {
  public static string Run() {
    var cel = Object.FindObjectsByType<SetorCidade>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var p = j.transform.position; var cam = Camera.main;
    var sb = new StringBuilder($"jog {p} cam {cam.transform.position} fov {cam.fieldOfView} far {cam.farClipPlane} lodBias {QualitySettings.lodBias} K {Shader.GetGlobalFloat("_SetorLodK")} layer0cull {cam.layerCullDistances[0]}\n");
    var alvo = new Vector3(371, 0, 371); var dir = (alvo - p); dir.y = 0; dir.Normalize();
    foreach (var s in cel.OrderBy(s => s.Distancia(p))) {
      var c = s.caixa.center - p; c.y = 0; float ao = Vector3.Dot(c, dir); float lado = (c - dir * ao).magnitude;
      if (ao < 0 || lado > 120) continue;
      var mr = s.GetComponent<MeshRenderer>(); var mf = s.GetComponent<MeshFilter>();
      sb.Append($"{s.chave} d={s.Distancia(p):F0} perto={s.Perto} distEnabled={(mr ? mr.enabled : false)} visivel={(mr ? mr.isVisible : false)} forceOff={(mr ? mr.forceRenderingOff : false)} malha={(mf && mf.sharedMesh ? mf.sharedMesh.vertexCount : -1)} layer={s.gameObject.layer} bounds={(mr ? mr.bounds.size : Vector3.zero)} det={s.detalhe.Length} detOff={s.detalhe.Count(r => r && r.forceRenderingOff)}\n");
    }
    return sb.ToString();
  }
}
