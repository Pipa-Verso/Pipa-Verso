// 08/12/2026 lista de 5, item 2a — bag com as pipas da coleção (save de teste, SemGravar): dá 2 pipas compradas (uma do lote 2 e uma
// das 49), abre a bag, lista os cartões e seleciona a primeira pipa da coleção; foto.
using System.Linq; using System.Reflection; using UnityEngine; using PipaVerse; using PipaVerse.Demo;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  static object Get(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); } return null; }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    EstadoDemo.SemGravar = true;
    var j = Object.FindFirstObjectByType<Jogo>(); var inv = (Inventario)Get(j, "inventario"); var est = (EstadoDemo)Get(j, "estado");
    var l2 = Catalogo.Itens.FirstOrDefault(i => i.tipo == "skin" && (i.modeloRef ?? "").StartsWith("Lote2/"));
    var m49 = Catalogo.Itens.FirstOrDefault(i => i.tipo == "skin" && !string.IsNullOrEmpty(i.modeloRef) && !i.modeloRef.StartsWith("Lote2/"));
    foreach (var s in new[] { l2, m49 }) if (s != null && !est.equip.skins.Contains(s.id)) est.equip.skins.Add(s.id);
    var peq = Equip.PipaEquipada(est.equip);
    inv.Abrir();
    var itens = (System.Collections.Generic.List<Catalogo.Item>)inv.GetType().GetMethod("Itens", F).Invoke(inv, null);
    var cart = itens.Where(i => i.eqTipo == "pipa").Select(i => $"{i.nome}[{i.oferta}{(string.IsNullOrEmpty(i.modeloRef) ? "" : " " + i.modeloRef)}]").ToArray();
    var sel = itens.FirstOrDefault(i => i.oferta == "pp_bag" && i.id != "pp_bag_");
    if (sel != null) inv.GetType().GetMethod("Selecionar", F).Invoke(inv, new object[] { sel });
    var acao = (UnityEngine.UI.Button)Get(inv, "acao");
    string n = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/lista5_2026-12-08/bag_pipas_colecao.png";
    System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(n)); ScreenCapture.CaptureScreenshot(n);
    return $"skins={string.Join(",", est.equip.skins)} | equipada skin='{peq?.skin}' | cartões de pipa: {string.Join(" ; ", cart)} | selecionado={sel?.nome} botão='{acao.GetComponentInChildren<UnityEngine.UI.Text>().text}' ativo={acao.interactable} | foto {n}";
  }
}
