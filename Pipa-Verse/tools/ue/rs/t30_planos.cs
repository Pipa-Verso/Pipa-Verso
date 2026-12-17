using UnityEngine; using System.Text; using System.Linq; using System.Collections.Generic;
// 29/10 T30: SÓ LEITURA — colisores de malha "planos" (sem espessura, uma face só: o CharacterController passa por trás) nos prédios/casas
public static class Script {
  static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  static readonly string[] Raizes = { "ReeloCityBairros/CasasNovas", "ReeloCityBairros/Bairro_Centro", "ReeloCityBairros/Bairro_LajeNova", "ReeloCityBairros/Bairro_Parque", "ReeloCityBairros/Bairro_Praca", "ReeloCityBairros/Bairro_Vila", "Lojas_Rodas" };
  public static string Run() {
    var sb = new StringBuilder(); int n = 0; var porNome = new Dictionary<string,int>();
    foreach (var rz in Raizes) { var g = GameObject.Find(rz); if (!g) continue;
      foreach (var mc in g.GetComponentsInChildren<MeshCollider>(false)) { if (!mc.enabled || mc.isTrigger || !mc.sharedMesh) continue;
        var mb = mc.sharedMesh.bounds; var s = Vector3.Scale(mb.size, mc.transform.lossyScale); s = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
        float mn = Mathf.Min(s.x, Mathf.Min(s.y, s.z)); float mx2 = s.x + s.y + s.z - mn - Mathf.Max(s.x, Mathf.Max(s.y, s.z));
        if (mn > 0.05f || mx2 < 0.8f) continue;
        // só os verticais (parede/vidro); piso plano é chão normal
        int ax = s.x == mn ? 0 : (s.y == mn ? 1 : 2); var nrm = ax == 0 ? mc.transform.right : (ax == 1 ? mc.transform.up : mc.transform.forward);
        if (Mathf.Abs(nrm.y) > 0.7f) continue;
        n++; var key = System.Text.RegularExpressions.Regex.Replace(mc.sharedMesh.name, @"[\d\._]+$", ""); porNome[key] = porNome.TryGetValue(key, out var v) ? v + 1 : 1;
        sb.AppendLine($"{Caminho(mc.transform)}\tmalha={mc.sharedMesh.name}\tcvx={mc.convex}\ttam=({s.x:F2},{s.y:F2},{s.z:F2})\ttri={mc.sharedMesh.triangles.Length/3}");
      } }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/predios/planos.txt", $"planos_verticais={n}\n" + string.Join("\n", porNome.OrderByDescending(x => x.Value).Select(x => x.Key + " x" + x.Value)) + "\n----\n" + sb);
    return $"planos_verticais={n} tipos={porNome.Count}";
  }
}
