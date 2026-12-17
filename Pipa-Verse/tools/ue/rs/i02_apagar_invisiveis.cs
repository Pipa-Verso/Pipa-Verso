using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text; using System.Collections.Generic;
// Lote 02/12/2026, item 02 (obstáculos invisíveis: "do nada ela fica flutuando e tem algo q trava ela", vários lugares do mapa).
// ARG (arquivo i02_modo.txt ao lado): simular | aplicar
// Apaga da fonte ReeloCity os objetos DESLIGADOS (sem desenho) que guardam colisor ligado: na build o gerador antigo da cópia
// (WebSetoresCenas.Separar, antes da linha o12l de 02/12) transformava esse colisor em parede/rampa invisível ligada no núcleo.
// Lista exata (fileID do GameObject + caminho) em tools/pedidos_2026-12-02/02_obstaculos_invisiveis/apagar_lista.tsv.
// Recusa um item se: não achar pelo fileID+nome, estiver LIGADO, tiver script (MonoBehaviour) na subárvore, tiver desenho ligado,
// ou não tiver colisor ligado. Fora da lista ficam Interiores/* (o jogo liga), Cap2_* (missão) e Torre_T* (lei das torres).
public static class Script {
  const string CENA = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  const string LISTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-02/02_obstaculos_invisiveis/apagar_lista.tsv";
  public static string Run() {
    string modo = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/rs/i02_modo.txt").Trim();
    if (EditorApplication.isPlaying) return "RECUSADO: editor em Play";
    // .PARAR_MEMORIA: regra nova (coordenador 16:5x) — editor já aberto pode ser usado com RAM livre >= 5 GB; conferido no bash antes de rodar
    var dono = "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity/dono.txt";
    if (!System.IO.File.Exists(dono) || !System.IO.File.ReadAllText(dono).Contains("item 02")) return "RECUSADO: trava do editor não é do item 02";
    var donoCena = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-02/travas/ReeloCity.unity/dono.txt";
    if (modo == "aplicar" && (!System.IO.File.Exists(donoCena) || !System.IO.File.ReadAllText(donoCena).Contains("item 02"))) return "RECUSADO: trava de arquivo ReeloCity.unity não é do item 02";
    for (int i = 0; i < EditorSceneManager.sceneCount; i++) { var sc = EditorSceneManager.GetSceneAt(i); if (sc.isDirty) return $"RECUSADO: cena aberta com mudança não salva ({sc.path}) — de outro agente, não descarto"; }
    var antes = EditorSceneManager.GetActiveScene().path;
    var cena = EditorSceneManager.OpenScene(CENA, OpenSceneMode.Single);
    var sb = new StringBuilder($"modo={modo} cena={cena.path}\n");
    // lista: fileID -> caminho
    var pedidos = new Dictionary<ulong, string>(); var porNome = new HashSet<string>();
    foreach (var l in System.IO.File.ReadAllLines(LISTA).Skip(1)) {
      var c = l.Split('\t'); if (c.Length < 2) continue;
      pedidos[ulong.Parse(c[0])] = c[1]; porNome.Add(c[1].Substring(c[1].LastIndexOf('/') + 1));
    }
    var achados = new Dictionary<ulong, GameObject>();
    foreach (var r in cena.GetRootGameObjects())
      foreach (var t in r.GetComponentsInChildren<Transform>(true)) {
        if (!porNome.Contains(t.name)) continue;
        var id = GlobalObjectId.GetGlobalObjectIdSlow(t.gameObject).targetObjectId;
        if (pedidos.ContainsKey(id)) achados[id] = t.gameObject;
      }
    var apagar = new List<GameObject>(); int recusas = 0, nCol = 0, faltam = 0;
    foreach (var kv in pedidos) {
      if (!achados.TryGetValue(kv.Key, out var g)) { sb.AppendLine($"  NÃO ACHADO (já apagado?): {kv.Value}"); faltam++; continue; }
      var cols = g.GetComponentsInChildren<Collider>(true).Where(c => c.enabled && !c.isTrigger).ToArray();
      var scripts = g.GetComponentsInChildren<MonoBehaviour>(true).Where(m => m != null).ToArray();
      bool desenha = g.GetComponentsInChildren<Renderer>(true).Any(rr => rr.enabled && rr.gameObject.activeInHierarchy);
      string motivo = g.activeSelf ? "está LIGADO" : scripts.Length > 0 ? "tem script " + scripts[0].GetType().Name : desenha ? "tem desenho ligado" : cols.Length == 0 ? "sem colisor ligado" : null;
      if (motivo != null) { sb.AppendLine($"  RECUSA {kv.Value}: {motivo}"); recusas++; continue; }
      apagar.Add(g); nCol += cols.Length;
    }
    sb.AppendLine($"lista={pedidos.Count} achados={achados.Count} faltam={faltam} recusas={recusas} -> apagar {apagar.Count} objetos ({nCol} colisores sem desenho)");
    if (recusas > 0) return sb + "RECUSADO (nada apagado): conferir as recusas";
    if (modo != "aplicar") return sb + "SIMULAR: nada gravado";
    foreach (var g in apagar) if (g != null) Object.DestroyImmediate(g);
    EditorSceneManager.MarkSceneDirty(cena);
    bool salvou = EditorSceneManager.SaveScene(cena);
    sb.AppendLine($"APLICADO: {apagar.Count} objetos apagados, cena salva={salvou}");
    if (!string.IsNullOrEmpty(antes) && antes != CENA) EditorSceneManager.OpenScene(antes, OpenSceneMode.Single);
    return sb.ToString();
  }
}
