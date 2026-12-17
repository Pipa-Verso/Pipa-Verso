// Item 11 (bicicleta entrando no chão no caminho): superfícies de piso visíveis SEM colisor (a roda acompanha o chão de baixo).
// Varre renderers deitados (bounds baixos e largos) perto do chão; mede se o raio de cima acerta ESTE objeto (tem colisor) ou outro abaixo.
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var s = new List<string>(); int n = 0;
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
    var b = r.bounds; if (b.size.y > 0.6f || b.size.x * b.size.z < 6f || b.min.y > 20f) continue;
    var nm = r.name.ToLower(); if (nm.Contains("rodape") || nm.Contains("friso") || nm.Contains("cimalha") || nm.Contains("telhado") || nm.Contains("laje") || nm.Contains("sinaliz") || nm.Contains("faixa") || nm.Contains("marca") || nm.Contains("sombra") || nm.Contains("agua") || nm.Contains("lago")) continue;
    if (r.GetComponent<Collider>()) continue; n++;
    // o raio acerta outra coisa abaixo, a quanto?
    var c = b.center; float dy = 0; if (Physics.Raycast(new Vector3(c.x, b.max.y + 2, c.z), Vector3.down, out var h, 10f)) dy = b.max.y - h.point.y;
    if (dy > 0.03f) s.Add($"{r.transform.parent?.name}/{r.name} área {b.size.x * b.size.z:F0}m² {dy * 100:F0}cm acima de {h.collider.name}");
  }
  return $"pisos sem colisor {n}; acima do colisor de baixo (>3 cm): {s.Count} | " + string.Join(" | ", s.Take(30)); } }
