// 24/11/2026 (P03): prova FORA do Play (orçamento de memória: o Play da cidade passa de 7 GB só para entrar).
// Abre o núcleo gerado (Gerado/Cidade/ReeloCity.unity) e, uma por vez, cada cena Perto da lista; para cada objeto roda o MESMO
// código do jogo (ColisorDoSetorNoObjeto.Assumir, chamado pelo InstaladorObjetosRua.Instalar) e confere:
//   colisor próprio sólido e ligado + "<nome>_colisor" do núcleo desligado = PROPRIO (consertado, 1 sólido só);
//   os dois ligados = DUPLICADO; nenhum = SEM_COLISOR; objeto não achado = NAO_ACHADO.
// Nada é gravado: cada cena Perto fecha sem salvar e o núcleo é reaberto sem salvar no fim.
// Lista: @LISTA@ (nome@Perto_x_y|...). Saída: production/qa/evidence/pedidos_2026-11-23/p03_bancos/editor_174.tsv
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using System.Linq; using System.Text;
public static class Script {
  const string LISTA = "@LISTA@";
  public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: nada feito";
    for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "cena suja aberta: nada feito";
    var nuc = EditorSceneManager.OpenScene("Assets/PipaVerse/Gerado/Cidade/ReeloCity.unity", OpenSceneMode.Single);
    var itens = LISTA.Split('|').Select(s => s.Split('@')).ToList();
    var sb = new StringBuilder("nome\tcelula\testado\tcolisor_proprio\tnucleo_ligado\tdist_cm\n");
    var cont = new System.Collections.Generic.Dictionary<string, int>();
    foreach (var g in itens.GroupBy(a => a[1])) {
      var cena = EditorSceneManager.OpenScene($"Assets/PipaVerse/Gerado/Cidade/Setores/{g.Key}.unity", OpenSceneMode.Additive);
      foreach (var a in g) {
        string nome = a[0], est; bool prop = false, nucLig = false; float dcm = -1;
        var go = cena.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject).FirstOrDefault(x => x.name == nome);
        if (go == null) est = "NAO_ACHADO";
        else {
          bool jaTinha = go.GetComponents<Collider>().Any(c => c.enabled && !c.isTrigger);
          if (!jaTinha) PipaVerse.GTA4.ColisorDoSetorNoObjeto.Assumir(go);
          prop = go.GetComponents<Collider>().Any(c => c.enabled && !c.isTrigger);
          var f = Object.FindObjectsByType<PipaVerse.Mundo.ColisorSetor>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                   .Where(m => m.gameObject.scene == nuc && m.name == nome + "_colisor")
                   .OrderBy(m => (m.transform.position - go.transform.position).sqrMagnitude).FirstOrDefault();
          if (f != null) { var c = f.GetComponent<Collider>(); nucLig = c != null && c.enabled; dcm = (f.transform.position - go.transform.position).magnitude * 100f; }
          est = prop && !nucLig ? "PROPRIO" : !prop && nucLig ? "NUCLEO" : prop && nucLig ? "DUPLICADO" : "SEM_COLISOR";
        }
        cont[est] = (cont.TryGetValue(est, out var n) ? n : 0) + 1;
        sb.Append($"{nome}\t{g.Key}\t{est}\t{prop}\t{nucLig}\t{dcm:0.00}\n");
      }
      EditorSceneManager.CloseScene(cena, true);
      // o núcleo volta ao estado do disco para a próxima célula (Assumir desligou colisores nele)
      foreach (var m in Object.FindObjectsByType<PipaVerse.Mundo.ColisorSetor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        if (m.gameObject.scene == nuc) foreach (var c in m.GetComponents<Collider>()) c.enabled = true;
      System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p03_bancos/editor_174.tsv", sb.ToString());
    }
    EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/Abertura.unity", OpenSceneMode.Single);   // descarta tudo (sem salvar) e volta à cena de antes
    return string.Join("; ", cont.Select(kv => kv.Key + "=" + kv.Value));
  }
}
