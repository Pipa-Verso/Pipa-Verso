// 06/11/2026 agente SS: SÓ LEITURA. Emula WebSetoresCenas.PorqueFica (sem as células: todo MeshRenderer estático conta) com a regra
// atual e com as etapas do SS, para estimar quantos renderizadores deixam de ficar presos no núcleo. Saída: SS_scripts/estimativa.txt
using System.Collections.Generic; using System.Linq; using System.Text; using UnityEngine; using UnityEditor;
public static class Script {
  static readonly string[] Atual = { "carro_", "Poste", "Biruta", "biruta", "Quadra_piso", "Trave_", "Campinho", "Passagem_Campinho", "grama",
            "Lago_agua", "Riacho_agua", "crate_1", "Cap2_", "Interior_", "Porta", "porta", "Vitrine", "Banco", "banco", "Barraca", "Toldo", "toldo",
            "Marquise", "marquise", "Cobertura", "Placa", "placa", "Lixeira", "lixeira", "Cone", "cone", "Hidrante", "Orelhao", "Caixa", "Oficina_Quintal" };
  // etapa 1: nomes que nenhum script procura na cena (ou só pelo colisor, que fica) saem; os exatos entram
  static string[] Sem(string[] a, params string[] tira) => a.Where(x => !tira.Contains(x)).ToArray();
  static string[] Com(string[] a, params string[] poe) => a.Concat(poe).ToArray();
  static readonly string[] Comeco = { "calcada", "asfalto", "grama_", "rua", "beco", "viela" };
  static readonly System.Type[] SoVisual = { typeof(Transform), typeof(MeshFilter), typeof(MeshRenderer), typeof(LODGroup) };
  static HashSet<Object> referidos; static PipaVerse.GTA4.TabelaObjetosRua tab;
  static GameObject Raiz(GameObject g) { var t = g.transform; GameObject m = g;
    for (int i = 0; i < 3 && t.parent != null && t.parent.parent != null; i++) { t = t.parent;
      if (t.GetComponents<Component>().Any(c => c != null && !SoVisual.Contains(c.GetType()) && !(c is Collider))) break;
      if (t.childCount > 64) break; m = t.gameObject; } return m; }
  static string Porque(GameObject raiz, string[] nucleo, bool comeco, bool colisores) {
    foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) {
      foreach (var n in nucleo) if (t.name.Contains(n)) return "nome " + n;
      var baixo = t.name.ToLowerInvariant();
      if (comeco && Comeco.Any(n => baixo.StartsWith(n))) return "chão que os animais procuram";
      var ficha = tab != null ? tab.Achar(t.name, null) : null;
      if (ficha != null && ficha.tomba) return "objeto de rua (tabela)";
      if (referidos.Contains(t.gameObject) || referidos.Contains(t)) return "referência de script";
      var r = t.GetComponent<Renderer>(); var col = t.GetComponent<Collider>();
      if (colisores && r != null && col != null) {
        if (PipaVerse.GTA4.ChuvaChao.EhChaoDeRua(r)) return "chão de rua com colisor (poças)";
        foreach (var m in r.sharedMaterials) if (m != null) { var n = m.name.ToLowerInvariant(); if (n.Contains("vidro") || n.Contains("glass") || n.Contains("folha") || n.Contains("leaf")) return "vidro/folha com colisor (câmera)"; } }
      foreach (var c in t.GetComponents<Component>()) { if (c == null) return "componente perdido"; if (c is Collider) continue;
        if (!SoVisual.Contains(c.GetType())) return "componente extra"; if (referidos.Contains(c)) return "referência de script"; }
      if ((r != null || col != null) && !t.gameObject.isStatic) return "não estático"; }
    return null; }
  public static string Run() {
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    tab = PipaVerse.GTA4.TabelaObjetosRua.Atual;
    referidos = new HashSet<Object>();
    foreach (var raiz in cena.GetRootGameObjects()) foreach (var mb in raiz.GetComponentsInChildren<MonoBehaviour>(true)) {
      if (mb == null || mb is PipaVerse.Mundo.SetorCidade) continue; var so = new SerializedObject(mb); var p = so.GetIterator();
      while (p.NextVisible(true)) if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue != null) referidos.Add(p.objectReferenceValue); }
    var raizes = new Dictionary<GameObject,int>();
    foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      if (r.gameObject.scene != cena || !r.gameObject.isStatic) continue; var g = Raiz(r.gameObject); raizes[g] = raizes.TryGetValue(g, out int q0) ? q0 + 1 : 1; }
    var e1 = Com(Sem(Atual, "Caixa", "Placa", "placa", "Cobertura", "Toldo", "toldo", "Marquise", "marquise", "Lixeira", "lixeira", "Cone", "cone", "Hidrante", "Orelhao"), "Caixa_Fundo", "Casa_G131_", "PF_Shop_", "PF_loja_");
    var e3 = Sem(e1, "Poste"); var e4 = Sem(e3, "Porta", "porta", "Banco", "banco", "Barraca");
    var etapas = new (string nome, string[] n, bool com, bool col)[] { ("atual", Atual, true, true), ("1 nomes exatos", e1, true, true),
      ("2 +ColisorSetor", e1, true, false), ("3 +postes", e3, true, false), ("4 +lugares", e4, true, false), ("5 +pisos dos cães", e4, false, false) };
    var sb = new StringBuilder(); int presoAtual = 0;
    foreach (var e in etapas) {
      var conta = new Dictionary<string,int>(); int livres = 0, presos = 0;
      foreach (var kv in raizes) { var q = Porque(kv.Key, e.n, e.com, e.col); if (q == null) livres += kv.Value; else { presos += kv.Value; conta[q] = conta.TryGetValue(q, out int z) ? z + kv.Value : kv.Value; } }
      if (e.nome == "atual") presoAtual = presos;
      sb.AppendLine($"{e.nome}: saem {livres}, presos {presos} (vs atual {presoAtual - presos:+0;-0;0}) | " + string.Join(", ", conta.OrderByDescending(k => k.Value).Select(k => k.Key + " " + k.Value))); }
    sb.Insert(0, $"MeshRenderers estáticos da ReeloCity (projeto principal, sem células: estimativa) {raizes.Values.Sum()} em {raizes.Count} raízes\n");
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-06/SS_scripts/estimativa.txt", sb.ToString());
    return sb.ToString(); } }
