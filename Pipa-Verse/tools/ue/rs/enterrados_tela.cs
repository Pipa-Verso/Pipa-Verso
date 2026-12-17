// Auditoria "nada entra no chão" (Play): por categoria, quanto a parte mais baixa (pés/rodas/malha) fica abaixo (enterrado) ou acima
// (flutuando) do chão embaixo dela. Chão = maior ponto da MascaraCenario abaixo, ignorando o próprio objeto.
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script {
  static float Chao(Vector3 p, Transform ignora) { var hs = Physics.RaycastAll(p + Vector3.up * 0.8f, Vector3.down, 3f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore).Where(h => !h.collider.transform.IsChildOf(ignora)).OrderBy(h => h.distance); return hs.Any() ? hs.First().point.y : float.NaN; }
  public static string Run() { if (!Application.isPlaying) return "fora do Play"; var sb = new System.Text.StringBuilder(); var cam = Camera.main.transform.position;
    void Cat(string nome, IEnumerable<(string n, Transform raiz, Vector3 ponto, float baixo)> itens, float sola) {
      int n = 0, ent = 0, flu = 0; var ex = new List<string>();
      foreach (var it in itens) { float c = Chao(it.ponto, it.raiz); if (float.IsNaN(c)) continue; n++; float d = it.baixo - sola - c;
        if (d < -0.03f) { ent++; if (ex.Count < 4) ex.Add($"{it.n} {d * 100:F0}cm @({it.ponto.x:F0},{it.ponto.z:F0})"); } else if (d > 0.08f) { flu++; if (ex.Count < 4) ex.Add($"{it.n} +{d * 100:F0}cm @({it.ponto.x:F0},{it.ponto.z:F0})"); } }
      sb.Append($"{nome}: {n} medidos, enterrados {ent}, flutuando {flu} {string.Join("; ", ex)} || "); }
    // pés (tornozelo − sola anatômica 11% da perna)
    IEnumerable<(string, Transform, Vector3, float)> Pes(IEnumerable<PipaVerse.Avatares.AvatarJogador> avs) { foreach (var av in avs) { if (!av.Raiz || !av.AnimatorVisivel) continue; if (!av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r => r.enabled)) continue; { var vp = Camera.main.WorldToViewportPoint(av.Raiz.position + Vector3.up); if (vp.z < 0.3f || vp.x < 0 || vp.x > 1 || vp.y < 0 || vp.y > 1) continue; } var a = av.AnimatorVisivel; var l = a.GetBoneTransform(HumanBodyBones.LeftFoot); var r2 = a.GetBoneTransform(HumanBodyBones.RightFoot); var q = a.GetBoneTransform(HumanBodyBones.Hips); var c = a.GetBoneTransform(HumanBodyBones.LeftUpperLeg); var j = a.GetBoneTransform(HumanBodyBones.LeftLowerLeg); if (!l || !r2 || !q || !c || !j) continue;
        float perna = Vector3.Distance(c.position, j.position) + Vector3.Distance(j.position, l.position) + Mathf.Abs(q.position.y - c.position.y); var pe = l.position.y < r2.position.y ? l : r2; yield return (av.name, av.Raiz, pe.position, pe.position.y - 0.11f * perna); } }
    var avs = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None);
    Cat("moradores (pé)", Pes(avs.Where(a => a.GetComponent<PipaVerse.Morador>())), 0f);
    Cat("pedestres Genies (pé)", Pes(avs.Where(a => a.name.StartsWith("PedestreGenies"))), 0f);
    Cat("jogador (pé)", Pes(avs.Where(a => a.GetComponentInParent<PipaVerse.Jogador>())), 0f);
    // rodas dos carros (trânsito + estacionados) e bikes: menor y das malhas de roda
    IEnumerable<(string, Transform, Vector3, float)> Rodas(IEnumerable<Transform> raizes) { foreach (var t in raizes) foreach (var r in t.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !r.name.ToLower().Contains("dental") && (r.name.ToLower().Contains("wheel") || r.name.ToLower().Contains("roda") || r.name.ToLower().Contains("pneu") || r.name.ToLower().Contains("tire")))) { var lb = r.localBounds; var sc = r.transform.lossyScale; float raio = Mathf.Max(lb.extents.y * Mathf.Abs(sc.y), lb.extents.z * Mathf.Abs(sc.z)); yield return (t.name + "/" + r.name, t, r.bounds.center, r.bounds.center.y - raio); } }
    var tr = GameObject.Find("TrafegoCidade"); if (tr) Cat("carros do trânsito (roda)", Rodas(tr.transform.Cast<Transform>()), 0f);
    var pov = GameObject.Find("PovoamentoCidade"); if (pov) Cat("carros estacionados (roda)", Rodas(pov.transform.Cast<Transform>().Where(t => t.name.ToLower().Contains("carro") || t.GetComponentsInChildren<Renderer>().Any(r => r.name.ToLower().Contains("wheel")))), 0f);
    Cat("bikes (roda)", Rodas(Object.FindObjectsByType<PipaVerse.Bicicleta>(FindObjectsSortMode.None).Select(b => b.transform)), 0f);
    // animais: menor y da malha
    IEnumerable<(string, Transform, Vector3, float)> Malha(IEnumerable<Transform> ts) { var bake = new Mesh(); foreach (var t in ts) { float mn = float.MaxValue; Vector3 c = t.position;
      foreach (var smr in t.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.enabled && r.sharedMesh)) { smr.BakeMesh(bake, true); var M = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one); foreach (var v in bake.vertices) { var w = M.MultiplyPoint3x4(v); if (w.y < mn) { mn = w.y; c = w; } } }
      foreach (var mf in t.GetComponentsInChildren<MeshFilter>().Where(f => f.sharedMesh && f.sharedMesh.isReadable && f.GetComponent<MeshRenderer>() && f.GetComponent<MeshRenderer>().enabled)) foreach (var v in mf.sharedMesh.vertices) { var w = mf.transform.TransformPoint(v); if (w.y < mn) { mn = w.y; c = w; } }
      if (mn < float.MaxValue) yield return (t.name, t, c, mn); } Object.Destroy(bake); }
    Cat("galinhas", Malha(Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(m => m.GetType().Name == "Galinha").Select(m => m.transform)), 0f);
    Cat("cães", Malha(Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(m => m.GetType().Name == "CaoDeRua").Select(m => m.transform)), 0f);
    return sb.ToString(); } }
