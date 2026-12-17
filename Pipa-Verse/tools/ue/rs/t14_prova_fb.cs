// t14 12/11 (PROVA, roda dentro do Play já aberto com a cidade): sombra em "V" na calçada do campo do Parque. ARG "sonda H": põe a hora H, e para pontos da calçada em volta de cada
// Poste_contorno (raio 5 m) acha os renderers que fazem sombra no ponto (raio do ponto na direção do sol × bounds). Leve: só bounds.
// ARG "ir N": jogador a 3 m do Poste_contorno N, olhando para ele.  ARG "lista NOME": renderers ativos cujo nome contém NOME.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Reflection;
public static class Script {
  const string ARG = "sonda 17.5";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var a = ARG.Split(' ');
    var postes = GameObject.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.StartsWith("Poste_contorno_") && t.parent && t.parent.name == "Bairro_Parque").OrderBy(t => t.name).ToList();
    if (a[0] == "ir") { var p = postes[int.Parse(a[1])]; var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>();
      var b = p.GetComponentInChildren<Renderer>().bounds; var c = b.center; c.y = 0;
      var dir = new Vector3(a.Length > 2 ? float.Parse(a[2]) : 1, 0, a.Length > 3 ? float.Parse(a[3]) : 0).normalized;
      var alvo = c + dir * 4f; if (Physics.Raycast(alvo + Vector3.up * 5, Vector3.down, out var h, 20)) alvo.y = h.point.y + 0.05f;
      jog.Teleportar(alvo); jog.transform.rotation = Quaternion.LookRotation(-dir);
      return $"jogador em {alvo:F1} olhando {p.name} c={c:F1}"; }
    if (a[0] == "foto") { ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t14_sombra_V/fotos/{a[1]}.png"); return "foto " + a[1]; }
    if (a[0] == "hora") { PipaVerse.CicloDiaNoite.DefinirHora(float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture)); return "hora " + a[1]; }
    if (a[0] == "lista") { var rs = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.name.Contains(a[1]));
      return string.Join("\n", rs.Take(40).Select(r => $"{CaminhoDe(r.transform)} {r.bounds.center:F1} {r.bounds.size:F2} sombra={r.shadowCastingMode} en={r.enabled}")); }
    // sonda
    float hora = float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture);
    PipaVerse.CicloDiaNoite.DefinirHora(hora);
    var sol = RenderSettings.sun; var paraSol = -sol.transform.forward;
    var todos = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.gameObject.activeInHierarchy && r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off && !(r is ParticleSystemRenderer)).ToArray();
    var cont = new Dictionary<Renderer, int>(); var onde = new Dictionary<Renderer, string>();
    foreach (var p in postes) { var b0 = p.GetComponentInChildren<Renderer>().bounds; var c = b0.center;
      for (float x = -5; x <= 5; x += 0.5f) for (float z = -5; z <= 5; z += 0.5f) {
        var q = new Vector3(c.x + x, 50, c.z + z); if (!Physics.Raycast(q, Vector3.down, out var h, 100)) continue;
        var ray = new Ray(h.point + paraSol * 0.05f, paraSol);
        foreach (var r in todos) { if (r.bounds.size.magnitude > 40) continue; if (r.bounds.IntersectRay(ray, out var dist) && dist < 400) { cont.TryGetValue(r, out var n); cont[r] = n + 1; if (!onde.ContainsKey(r)) onde[r] = $"{p.name} d={dist:F0}m"; } } } }
    var res = cont.OrderByDescending(k => k.Value).Select(k => $"{k.Value}× {CaminhoDe(k.Key.transform)} [{k.Key.GetType().Name}] c={k.Key.bounds.center:F1} tam={k.Key.bounds.size:F2} {onde[k.Key]}");
    var txt = $"hora={hora} sol={sol.transform.forward:F2} renderers={todos.Length} postes={postes.Count}\n" + string.Join("\n", res);
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t14_sombra_V/sonda.txt", txt);
    return txt.Length > 3000 ? txt.Substring(0, 3000) : txt;
  }
  static string CaminhoDe(Transform t) { var s = t.name; for (var p = t.parent; p; p = p.parent) s = p.name + "/" + s; return s; }
}
