// 20/10/2026: só leitura — o que fica entre a câmera da prévia da barbearia e o avatar
using UnityEngine; using System.Reflection; using System.Text; using System.Linq;
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    var c = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(x => x.name == "CamPreviewGenies");
    if (c == null) return "sem CamPreviewGenies";
    sb.AppendLine($"cam en={c.enabled} pos={c.transform.position} mask={c.cullingMask} clear={c.clearFlags} near={c.nearClipPlane} hdr={c.allowHDR} rt={(c.targetTexture? c.targetTexture.format+" "+c.targetTexture.graphicsFormat+" srgb="+c.targetTexture.sRGB:"null")}");
    var ud = c.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
    if (ud) sb.AppendLine($"pp={ud.renderPostProcessing} vol={ud.volumeLayerMask.value} trig={ud.volumeTrigger}");
    sb.AppendLine($"fog={RenderSettings.fog} {RenderSettings.fogMode} dens={RenderSettings.fogDensity} cor={RenderSettings.fogColor} start={RenderSettings.fogStartDistance} end={RenderSettings.fogEndDistance}");
    var cg = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).FirstOrDefault(m => m.GetType().Name == "CriacaoGenies");
    var bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var alvo = cg ? cg.GetType().GetField("alvo", bf).GetValue(cg) as Transform : null;
    Vector3 centro = alvo ? alvo.position + Vector3.up * 0.9f : c.transform.position + c.transform.forward * 2.7f;
    sb.AppendLine($"alvo={(alvo?alvo.position.ToString():"null")} dist={(centro - c.transform.position).magnitude:F2}");
    var a = c.transform.position; var d = centro - a; float L = d.magnitude; var ray = new Ray(a, d / L);
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
        if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
        if (((1 << r.gameObject.layer) & c.cullingMask) == 0) continue;
        if (r.bounds.IntersectRay(ray, out float t) && t < L - 0.3f) {
            var m = r.sharedMaterial;
            sb.AppendLine($"  t={t:F2} {r.name} pai={(r.transform.parent?r.transform.parent.name:"")} lay={r.gameObject.layer} mat={(m?m.name+" sh="+m.shader.name+" q="+m.renderQueue:"null")} ext={r.bounds.extents}");
        }
    }
    foreach (var h in Physics.RaycastAll(ray, L, ~0, QueryTriggerInteraction.Ignore)) sb.AppendLine($"  col t={h.distance:F2} {h.collider.name}");
    return sb.ToString();
} }
