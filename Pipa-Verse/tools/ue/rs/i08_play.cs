// ITEM 8 (29/10): LEITURA no Play (não muda nada): estado real da noite (ambiente, sonda, névoa, pós do stack, sol, luzes dos
// postes) + posição na tela do chão embaixo dos postes mais perto (para medir o pixel no print). ARG: nome do print.
using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var ci = PipaVerse.CicloDiaNoite.Instancia;
    if (ARG.StartsWith("quem ")) {   // quem x,y (pixel do print, origem em cima): quais renderers desenham o chão ali
      var c = ARG.Substring(5).Split(','); var cm = Camera.main; float sx = float.Parse(c[0]) * Screen.width / 1476f, sy = Screen.height - float.Parse(c[1]) * Screen.height / 717f;
      var ray = cm.ScreenPointToRay(new Vector3(sx, sy, 0)); string q = "";
      if (Physics.Raycast(ray, out var hh, 300f)) {
        q += "colisor " + hh.collider.name + " em " + hh.point.ToString("0.00") + System.Environment.NewLine;
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
          if (!r.enabled || !r.gameObject.activeInHierarchy) continue; var b = r.bounds; b.Expand(0.3f); if (!b.Contains(hh.point)) continue;
          if (b.size.y > 30f) continue;
          string ms = ""; foreach (var m in r.sharedMaterials) ms += (m ? m.name + "[" + m.shader.name + " kw=" + string.Join(" ", m.shaderKeywords) + "]" : "null") + " ";
          var lg = r.GetComponentInParent<LODGroup>(); q += "  " + r.name + " (" + r.GetType().Name + ", pai " + (r.transform.parent ? r.transform.parent.name : "-") + ", lod=" + (lg ? lg.name : "-") + ", ligthLayer=" + r.renderingLayerMask + ") " + ms + System.Environment.NewLine;
        }
      }
      return q;
    }
    if (ARG == "volta") { ci.enabled = true; return "CicloDiaNoite religado"; }
    if (ARG.StartsWith("tune ")) {   // tune F;A;P : desliga o Update do ciclo e multiplica luzes dos postes/ambiente, soma exposição
      var a = ARG.Substring(5).Split(';'); var ic = System.Globalization.CultureInfo.InvariantCulture;
      float F = float.Parse(a[0], ic), A = float.Parse(a[1], ic), P = float.Parse(a[2], ic);
      ci.enabled = false;
      foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.name == "luz_poste" && l.enabled) l.intensity *= F;
      RenderSettings.ambientSkyColor *= A; RenderSettings.ambientEquatorColor *= A; RenderSettings.ambientGroundColor *= A;
      var sh = RenderSettings.ambientProbe; sh *= A; RenderSettings.ambientProbe = sh;
      var aj = (ColorAdjustments)typeof(PipaVerse.CicloDiaNoite).GetField("ajuste", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(ci);
      if (aj != null) aj.postExposure.value += P;
      return "tune F=" + F + " A=" + A + " P=" + P + " (ciclo desligado)";
    }
    string s = "hora=" + PipaVerse.CicloDiaNoite.Hora.ToString("0.00") + " noite=" + PipaVerse.CicloDiaNoite.Noite.ToString("0.00") + "\n";
    var sol = RenderSettings.sun; if (sol) s += "sol I=" + sol.intensity.ToString("0.000") + " cor=" + sol.color + " rot=" + sol.transform.eulerAngles.ToString("0") + "\n";
    s += "amb mode=" + RenderSettings.ambientMode + " sky=" + RenderSettings.ambientSkyColor + " eq=" + RenderSettings.ambientEquatorColor + " gr=" + RenderSettings.ambientGroundColor + " int=" + RenderSettings.ambientIntensity + "\n";
    var p = RenderSettings.ambientProbe; s += "sonda L0 rgb=" + p[0,0].ToString("0.0000") + "," + p[1,0].ToString("0.0000") + "," + p[2,0].ToString("0.0000") + " refl=" + RenderSettings.reflectionIntensity.ToString("0.00") + "\n";
    s += "fog=" + RenderSettings.fog + " " + RenderSettings.fogMode + " " + RenderSettings.fogStartDistance.ToString("0") + ".." + RenderSettings.fogEndDistance.ToString("0") + " cor=" + RenderSettings.fogColor + "\n";
    var st = VolumeManager.instance.stack;
    var ca = st.GetComponent<ColorAdjustments>(); var tm = st.GetComponent<Tonemapping>(); var wb = st.GetComponent<WhiteBalance>(); var bl = st.GetComponent<Bloom>(); var vg = st.GetComponent<Vignette>();
    s += "stack: postExposure=" + ca.postExposure.value.ToString("0.000") + " contraste=" + ca.contrast.value + " sat=" + ca.saturation.value + " filtro=" + ca.colorFilter.value + " tonemap=" + tm.mode.value + " temp=" + wb.temperature.value.ToString("0.0") + " bloom=" + bl.intensity.value + " vinheta=" + vg.intensity.value + "\n";
    foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None)) s += "  volume " + v.name + " global=" + v.isGlobal + " peso=" + v.weight + " prio=" + v.priority + " ativo=" + v.isActiveAndEnabled + "\n";
    var cam = Camera.main; s += "cam=" + (cam ? cam.name + " " + cam.transform.position.ToString("0.0") + " hdr=" + cam.allowHDR : "-") + "\n";
    var ud = cam ? cam.GetComponent<UniversalAdditionalCameraData>() : null; if (ud) s += "  pós=" + ud.renderPostProcessing + " AA=" + ud.antialiasing + " renderer?" + "\n";
    var luzes = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.enabled && l.type != LightType.Directional && l.intensity > 0.01f).ToList();
    var postes = luzes.Where(l => l.name == "luz_poste").ToList();
    s += "luzes pontuais/spot acesas=" + luzes.Count + " (postes " + postes.Count + ", força " + (postes.Count > 0 ? postes.Min(l => l.intensity).ToString("0") + ".." + postes.Max(l => l.intensity).ToString("0") : "-") + ", alcance " + (postes.Count > 0 ? postes.Max(l => l.range).ToString("0") : "-") + ")\n";
    foreach (var l in luzes.Where(l => l.name != "luz_poste").Take(8)) s += "  outra luz " + l.name + " " + l.type + " I=" + l.intensity.ToString("0.0") + "\n";
    if (cam) {
      int n = 0;
      foreach (var l in postes.OrderBy(l => (l.transform.position - cam.transform.position).sqrMagnitude)) {
        if (n >= 4) break;
        if (!Physics.Raycast(l.transform.position + Vector3.down * 0.6f, Vector3.down, out var h, 30f)) continue;
        var sp = cam.WorldToScreenPoint(h.point + Vector3.up * 0.03f); if (sp.z < 1 || sp.x < 5 || sp.y < 5 || sp.x > Screen.width - 5 || sp.y > Screen.height - 5) continue;
        if (Physics.Linecast(cam.transform.position, h.point + Vector3.up * 0.3f)) continue;
        s += "  CHAO sob poste: tela=" + ((int)sp.x) + "," + ((int)(Screen.height - sp.y)) + " (" + h.collider.name + ")\n"; n++;
      }
      s += "tela=" + Screen.width + "x" + Screen.height + "\n";
    }
    if (ARG.Length > 0 && ARG != "-") ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/item08_luz_postes/fotos/play_" + ARG + ".png");
    System.IO.File.AppendAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/item08_luz_postes/fotos/play_medicoes.txt", "[" + ARG + "]\n" + s + "\n");
    return s;
  }
}
