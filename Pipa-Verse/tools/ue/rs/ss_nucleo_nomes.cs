// 06/11/2026 agente SS: SÓ LEITURA. Quantos renderizadores estáticos ficariam no núcleo por cada nome da lista Nucleo do WebSetoresCenas
// (mesma regra Raiz/PorqueFica, sem as células: estimativa). Saída em tools/agentes_2026-11-06/SS_scripts/nucleo_nomes.txt
using System.Collections.Generic; using System.Linq; using System.Text; using UnityEngine;
public static class Script {
  static readonly string[] Nucleo = { "carro_", "Poste", "Biruta", "biruta", "Quadra_piso", "Trave_", "Campinho", "Passagem_Campinho", "grama",
            "Lago_agua", "Riacho_agua", "crate_1", "Cap2_", "Interior_", "Porta", "porta", "Vitrine", "Banco", "banco", "Barraca", "Toldo", "toldo",
            "Marquise", "marquise", "Cobertura", "Placa", "placa", "Lixeira", "lixeira", "Cone", "cone", "Hidrante", "Orelhao", "Caixa", "Oficina_Quintal" };
  static readonly string[] Comeco = { "calcada", "asfalto", "grama_", "rua", "beco", "viela" };
  static readonly System.Type[] SoVisual = { typeof(Transform), typeof(MeshFilter), typeof(MeshRenderer), typeof(LODGroup) };
  static GameObject Raiz(GameObject g) { var t = g.transform; GameObject m = g;
    for (int i = 0; i < 3 && t.parent != null && t.parent.parent != null; i++) { t = t.parent;
      if (t.GetComponents<Component>().Any(c => c != null && !SoVisual.Contains(c.GetType()) && !(c is Collider))) break;
      if (t.childCount > 64) break; m = t.gameObject; } return m; }
  public static string Run() {
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    var raizes = new HashSet<GameObject>(); int total = 0;
    foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      if (r.gameObject.scene != cena || !r.gameObject.isStatic) continue; total++; raizes.Add(Raiz(r.gameObject)); }
    var porToken = new Dictionary<string, int>(); var ex = new Dictionary<string, Dictionary<string,int>>(); int livres = 0;
    foreach (var raiz in raizes) {
      var rs = raiz.GetComponentsInChildren<MeshRenderer>(true); string tok = null, nome = null;
      foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) {
        foreach (var n in Nucleo) if (t.name.Contains(n)) { tok = n; nome = t.name; break; }
        if (tok != null) break;
        var b = t.name.ToLowerInvariant(); foreach (var n in Comeco) if (b.StartsWith(n)) { tok = "comeco:" + n; nome = t.name; break; }
        if (tok != null) break; }
      if (tok == null) { livres += rs.Length; continue; }
      porToken[tok] = porToken.TryGetValue(tok, out int q) ? q + rs.Length : rs.Length;
      if (!ex.TryGetValue(tok, out var d)) ex[tok] = d = new Dictionary<string,int>();
      string chave = System.Text.RegularExpressions.Regex.Replace(nome, @"[\s_\.\(\)]*\d+[\)]*$", "");
      d[chave] = d.TryGetValue(chave, out int z) ? z + rs.Length : rs.Length; }
    var sb = new StringBuilder($"renderizadores estáticos {total}, raízes {raizes.Count}, sem nome do núcleo {livres}\n");
    foreach (var kv in porToken.OrderByDescending(k => k.Value))
      sb.AppendLine($"{kv.Key}\t{kv.Value}\t" + string.Join("; ", ex[kv.Key].OrderByDescending(k => k.Value).Take(12).Select(k => k.Key + "=" + k.Value)));
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-06/SS_scripts/nucleo_nomes.txt", sb.ToString());
    return sb.ToString().Split('\n')[0];
  }
}
