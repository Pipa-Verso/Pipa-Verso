// [20/10/2026] R2 — SÓ LEITURA, depois de aplicar: raios ao longo das duas guias da Vila (a cada 0,25 m).
// Faixa n de -0,28 a 1,20: o raio tem de bater em peça do kit (R2_*) ou na calçada (Calcadas), nunca em grama/vazio/pedra;
// junto às costas da guia (n 0,15..0,20) mede o degrau guia×calçada (fresta = queda > 1 cm ou raio que passa).
using UnityEngine; using UnityEditor; using System.Linq; using System.IO; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play"; Physics.SyncTransforms();
    var js = JObject.Parse(File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R2/unity/curvas_unity.json"));
    var sb = new System.Text.StringBuilder(); int raios = 0, falhas = 0, frestas = 0, pedra = 0; var nomesFalha = new Dictionary<string, int>(); var exemplos = new List<string>(); var ex2 = new List<string>();
    foreach (var kv in js) { var o = (JObject)kv.Value; var p = o["p"].Select(a => new Vector2((float)a[0], (float)a[1])).ToArray(); var n = o["n"].Select(a => new Vector2((float)a[0], (float)a[1])).ToArray(); var s = o["s"].Select(a => (float)a).ToArray();
      for (int i = 1; i + 1 < p.Length; i++) {
        foreach (var nn in new[] { -0.28f, -0.15f, -0.02f, 0.03f, 0.08f, 0.14f, 0.17f, 0.19f, 0.25f, 0.45f, 0.70f, 0.95f, 1.20f }) {
          var q = p[i] + n[i] * nn; raios++;
          var h = Physics.RaycastAll(new Vector3(q.x, 2f, q.y), Vector3.down, 2.5f).OrderByDescending(r => r.point.y).FirstOrDefault();
          string nm = h.collider ? h.collider.name : "VAZIO";
          bool ok = h.collider && (nm.StartsWith("R2_") || nm == "Calcadas" || nm.StartsWith("Poste") || nm.StartsWith("SM_") || nm.StartsWith("Collider_") || nm.Contains("Lixeira") || nm.Contains("Banco") || nm.Contains("Placa") || nm.Contains("palmeira") || nm.Contains("Arvore") || nm.StartsWith("Object_"));
          if (nm.Contains("Pedras")) pedra++;
          if (!ok) { falhas++; nomesFalha[nm] = (nomesFalha.TryGetValue(nm, out var c) ? c : 0) + 1; if (nm != "Chao_grama_cidade" && ex2.Count < 30) ex2.Add($"{kv.Key} s={s[i]:F1} n={nn:F2} ({q.x:F2},{q.y:F2}) -> {nm}@{(h.collider ? h.point.y : -9):F3}"); if (exemplos.Count < 12) exemplos.Add($"{kv.Key} s={s[i]:F1} n={nn:F2} ({q.x:F2},{q.y:F2}) -> {nm}@{(h.collider ? h.point.y : -9):F3}"); }
        }
        // fresta guia x calçada: compara a cota logo antes e logo depois das costas da guia (n 0,15 e 0,19)
        var a1 = p[i] + n[i] * 0.15f; var a2 = p[i] + n[i] * 0.19f;
        var h1 = Physics.RaycastAll(new Vector3(a1.x, 2f, a1.y), Vector3.down, 2.5f).OrderByDescending(r => r.point.y).FirstOrDefault();
        var h2 = Physics.RaycastAll(new Vector3(a2.x, 2f, a2.y), Vector3.down, 2.5f).OrderByDescending(r => r.point.y).FirstOrDefault();
        if (!h1.collider || !h2.collider || Mathf.Abs(h1.point.y - h2.point.y) > 0.01f) { frestas++; if (exemplos.Count < 24) exemplos.Add($"FRESTA {kv.Key} s={s[i]:F1} y {(h1.collider ? h1.point.y : -9):F3}/{(h2.collider ? h2.point.y : -9):F3} {(h1.collider ? h1.collider.name : "-")}/{(h2.collider ? h2.collider.name : "-")}"); }
      } }
    int pedrasObj = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(t => t.name.StartsWith("Objeto_4_Pedras") || t.name.StartsWith("Objeto_6_Pedras") || t.name == "Rampa_G131_T1" || t.name == "Guia_pontas_G131_T1");
    sb.Append($"raios {raios}, falhas {falhas} ({string.Join(", ", nomesFalha.Select(k => k.Key + ":" + k.Value))}), raios em pedra {pedra}, frestas guia×calçada {frestas}, objetos antigos restantes {pedrasObj}; outros: {string.Join(" | ", ex2)}; ex: {string.Join(" | ", exemplos)}");
    return sb.ToString(); } }
