// T31 (22/11/2026): postes invisíveis com sombra e colisor. SÓ LÊ (não muda nada). Em Play por setores.
// ARG = "<rotulo>;<raio>;<pontos>"  pontos = "x,z|x,z|..." — para cada ponto: teleporta o jogador, espera os setores (35 s) e faz o
// censo de todo COLISOR com forma de poste (altura 2,5–16 m, largura ≤ 1,6 m, ou nome/pai com "oste") até <raio> m do ponto.
// Para cada colisor: procura os renderizadores que ocupam o mesmo lugar (caixa XZ cruzando a do colisor, altura ≥ 40% da dele) e diz se
// algum deles APARECE NA CÂMERA (ligado, ativo, sem forceRenderingOff, sem ShadowsOnly, camada na câmera, malha com vértices, material
// com shader válido) e se algum faz SOMBRA. Saída: tools/pedidos_2026-11-22/t31_postes/censo_<rotulo>.txt (+ andamento).
using UnityEngine; using UnityEngine.Rendering; using System.Collections; using System.Collections.Generic; using System.Linq; using System.Text;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t31_postes/";
  static string Cam(Transform t) { string c = t.name; for (var p = t.parent; p; p = p.parent) c = p.name + "/" + c; return t.gameObject.scene.name + ":" + c; }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = PipaVerse.Jogador.Atual; if (j == null || jog == null) return "sem Jogo/jogador";
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    var pa = "@ARG@".Split(';'); string rot = pa[0]; float R = float.Parse(pa[1], ci); var pts = pa[2].Split('|');
    string arq = DIR + "censo_" + rot + ".txt", and = DIR + "andamento_" + rot + ".txt";
    System.IO.File.WriteAllText(arq, ""); System.IO.File.WriteAllText(and, "inicio " + System.DateTime.Now + "\n");
    float Chao(float x, float z) { float b = float.NaN; foreach (var h in Physics.RaycastAll(new Vector3(x, 400f, z), Vector3.down, 800f, ~0, QueryTriggerInteraction.Ignore)) { var tr = h.collider.transform; if (tr.parent != null && tr.parent.name.StartsWith("FlorestaColisores")) continue; if (float.IsNaN(b) || h.point.y > b) b = h.point.y; } return float.IsNaN(b) ? 0f : b; }
    IEnumerator Co() {
      var vistos = new HashSet<int>();
      foreach (var p in pts) {
        var a = p.Split(','); float x = float.Parse(a[0], ci), z = float.Parse(a[1], ci);
        jog.Teleportar(new Vector3(x, Chao(x, z) + 0.05f, z));
        var dono = new object(); for (float t = 0; t < 35f; t += Time.unscaledDeltaTime) { PipaVerse.Mundo.StreamingSetores.Fixar(dono, new Vector3(x, 0, z), R, 2f); yield return null; }
        jog.Teleportar(new Vector3(x, Chao(x, z) + 0.05f, z));
        for (float t = 0; t < 3f; t += Time.unscaledDeltaTime) { PipaVerse.Mundo.StreamingSetores.Fixar(dono, new Vector3(x, 0, z), R, 2f); yield return null; }
        var cam = Camera.main; int mask = cam != null ? cam.cullingMask : ~0;
        var centro = new Vector3(x, 0, z);
        var rends = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)
          .Where(r => r is MeshRenderer && Vector2.Distance(new Vector2(r.bounds.center.x, r.bounds.center.z), new Vector2(x, z)) < R + 30f).ToList();
        var sb = new StringBuilder(); int nPoste = 0, nVis = 0, nSombraSo = 0, nNada = 0;
        foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)) {
          if (!c.enabled || c.isTrigger || !c.gameObject.activeInHierarchy) continue;
          var b = c.bounds; if (Vector2.Distance(new Vector2(b.center.x, b.center.z), new Vector2(x, z)) > R) continue;
          string cam2 = Cam(c.transform); bool nome = cam2.ToLowerInvariant().Contains("oste");
          bool forma = b.size.y >= 2.5f && b.size.y <= 16f && Mathf.Max(b.size.x, b.size.z) <= 1.6f;
          if (!(forma || (nome && b.size.y >= 1.5f && Mathf.Max(b.size.x, b.size.z) <= 3f))) continue;
          if (!vistos.Add(c.GetInstanceID())) continue;
          nPoste++;
          var ex = b; ex.Expand(new Vector3(0.5f, 0f, 0.5f));
          bool vis = false, sombra = false; var info = new List<string>();
          foreach (var r in rends) {
            var rb = r.bounds;
            if (rb.max.x < ex.min.x || rb.min.x > ex.max.x || rb.max.z < ex.min.z || rb.min.z > ex.max.z) continue;
            if (rb.size.y < 0.4f * b.size.y || rb.min.y > b.min.y + 0.5f * b.size.y) continue;
            if (Mathf.Max(rb.size.x, rb.size.z) > 40f) continue;   // chão/prédio grande que só passa por cima
            var mf = r.GetComponent<MeshFilter>(); var m = mf != null ? mf.sharedMesh : null;
            bool malha = m != null && m.vertexCount > 0;
            bool mat = r.sharedMaterials.Length > 0 && r.sharedMaterials.All(q => q != null && q.shader != null && q.shader.isSupported && q.shader.name != "Hidden/InternalErrorShader");
            bool liga = r.enabled && r.gameObject.activeInHierarchy;
            bool aparece = liga && !r.forceRenderingOff && r.shadowCastingMode != ShadowCastingMode.ShadowsOnly && ((mask >> r.gameObject.layer) & 1) == 1 && malha && mat;
            bool fazSombra = liga && !r.forceRenderingOff && r.shadowCastingMode != ShadowCastingMode.Off && malha;
            var lg = r.GetComponentInParent<LODGroup>(true);
            string lod = "";
            if (lg != null) { var ls = lg.GetLODs(); int idx = -1; for (int i = 0; i < ls.Length; i++) if (ls[i].renderers.Contains(r)) idx = i; lod = $" lod={idx}/{ls.Length} lgOn={lg.enabled}"; }
            if (aparece) vis = true; if (fazSombra) sombra = true;
            if (info.Count < 6) info.Add($"{(aparece ? "VIS" : "inv")}{(fazSombra ? "+sombra" : "")} {Cam(r.transform)} on={liga} fro={r.forceRenderingOff} sc={r.shadowCastingMode} cam={((mask >> r.gameObject.layer) & 1) == 1} malha={(m != null ? m.name + ":" + m.vertexCount : "null")} mats={string.Join("/", r.sharedMaterials.Select(q => q == null ? "NULL" : q.name + "(" + (q.shader != null ? q.shader.name : "sem") + ")"))} isVis={r.isVisible} h={rb.size.y:F1}{lod}");
          }
          string est = vis ? "OK" : sombra ? "SOMBRA_SEM_POSTE" : "SO_COLISOR";
          if (vis) nVis++; else if (sombra) nSombraSo++; else nNada++;
          if (!vis) { sb.AppendLine($"{est} col={cam2} [{c.GetType().Name}] centro=({b.center.x:F1},{b.min.y:F1},{b.center.z:F1}) alt={b.size.y:F1} larg={Mathf.Max(b.size.x, b.size.z):F2}"); foreach (var s in info) sb.AppendLine("    " + s); }
        }
        System.IO.File.AppendAllText(arq, $"== ponto ({x},{z}) raio {R}: colisores de poste {nPoste} | com poste visível {nVis} | sombra sem poste {nSombraSo} | só colisor {nNada}\n" + sb);
        System.IO.File.AppendAllText(and, $"ponto {x},{z} ok {nPoste}/{nVis}/{nSombraSo}/{nNada}\n");
      }
      System.IO.File.AppendAllText(and, "fim\n");
    }
    j.StartCoroutine(Co()); return $"indo {pts.Length} pontos";
  }
}
