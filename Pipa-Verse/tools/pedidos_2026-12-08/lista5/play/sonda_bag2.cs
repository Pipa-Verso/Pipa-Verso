// 08/12/2026 lista de 5, item 2a — aperta "Empinar esta" na pipa selecionada, fecha a bag (o jogo reaplica o equipamento), lança a pipa
// e mede se ela está visível (renderers ligados com malha) e qual modelo foi aplicado.
using System.Linq; using System.Reflection; using UnityEngine; using PipaVerse; using PipaVerse.Demo;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  static object Get(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); } return null; }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<Jogo>(); var inv = (Inventario)Get(j, "inventario"); var est = (EstadoDemo)Get(j, "estado");
    var acao = (UnityEngine.UI.Button)Get(inv, "acao"); var msg0 = acao.GetComponentInChildren<UnityEngine.UI.Text>().text;
    acao.onClick.Invoke();
    var msg = ((UnityEngine.UI.Text)Get(inv, "mensagem")).text;
    inv.Fechar();
    var p = (Pipa)Get(j, "pipa"); var jog = Object.FindFirstObjectByType<Jogador>();
    if (p.state != EstadoPipa.Voando) { if (p.state != EstadoPipa.Guardada) p.Guardar(); p.Lancar(jog.PosicaoMao()); j.GetType().GetField("empinando", F).SetValue(j, true); }
    var raizGo = (GameObject)Get(p, "raiz"); var raiz = raizGo != null ? raizGo.transform : null; string vis = "?";
    if (raiz != null) { var rs = raiz.GetComponentsInChildren<Renderer>(true); vis = $"{rs.Count(r => r.enabled && r.gameObject.activeInHierarchy)}/{rs.Length} renderers ligados, malhas com vértices {rs.OfType<MeshRenderer>().Count(r => r.GetComponent<MeshFilter>()?.sharedMesh?.vertexCount > 0)}, materiais com textura {rs.Count(r => r.sharedMaterial != null && r.sharedMaterial.mainTexture != null)}"; }
    return $"botão '{msg0}' → '{msg}' | skin equipada agora '{Equip.PipaEquipada(est.equip)?.skin}' | modelo aplicado '{Get(j, "pipaModeloAplicado")}' | pipa {p.state} visível: {vis}";
  }
}
