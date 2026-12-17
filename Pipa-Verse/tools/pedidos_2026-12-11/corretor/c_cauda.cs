// Pedido 11/12 item 3 (CQ etapa 1b): prova da cauda com física das pipas-modelo no tamanho comprado. ARG = curta | media | longa [;modelo].
// Pipa equipada sem skin de modelo com cauda própria → põe a 1ª skin do catálogo cujo modelo tem cauda (só no Play de teste, sem gravar);
// muda ItemEq.rabiola, reaplica o equipamento pelo caminho do jogo (AplicarPipaEquipada) e empina. Devolve o fator e o comprimento da cauda.
using UnityEngine; using System.Reflection; using System.Linq; using System.Collections;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
 public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var t = typeof(PipaVerse.Jogo);
  var est = t.GetField("estado", F).GetValue(j); var eq = est.GetType().GetField("equip", F).GetValue(est) as PipaVerse.Demo.EstadoEquipamento;
  var p = PipaVerse.Demo.Equip.PipaEquipada(eq); if (p == null) return "sem pipa";
  var sk = string.IsNullOrEmpty(p.skin) ? null : PipaVerse.Demo.Catalogo.De(p.skin);
  if (sk == null || string.IsNullOrEmpty(sk.modeloRef) || !PipaVerse.PipasModelos.TemCauda(sk.modeloRef)) { var c = PipaVerse.Demo.Catalogo.Itens.FirstOrDefault(i => !string.IsNullOrEmpty(i.modeloRef) && PipaVerse.PipasModelos.TemCauda(i.modeloRef)); if (c == null) return "nenhuma skin com cauda"; p.skin = c.id; sk = c; }
  var arg = "@ARG@".Split(';'); string tam = arg[0];
  if (arg.Length > 1) { var c2 = PipaVerse.Demo.Catalogo.Itens.FirstOrDefault(i => i.modeloRef == arg[1]); if (c2 == null) return "sem skin do modelo " + arg[1]; p.skin = c2.id; sk = c2; } p.rabiola = tam == "media" ? "" : tam; p.rasgada = false;
  t.GetMethod("AplicarPipaEquipada", F).Invoke(j, null);
  var pipa = (PipaVerse.Pipa)t.GetField("pipa", F).GetValue(j);
  if (!(bool)t.GetField("empinando", F).GetValue(j)) { var jog = (PipaVerse.Jogador)t.GetField("jogador", F).GetValue(j); pipa.Lancar(jog.PosicaoMao()); t.GetField("empinando", F).SetValue(j, true); }
  var cf = pipa.CaudaModelo; if (cf == null) return $"skin {sk.id} modelo {sk.modeloRef}: sem CaudaFisica (tail={pipa.tail})";
  float maior = 0f; var lista = typeof(PipaVerse.CaudaFisica).GetField("cadeias", F).GetValue(cf) as IList; float esc = cf.transform.lossyScale.x;
  foreach (var ch in lista) { var L = ch.GetType().GetField("L").GetValue(ch) as float[]; maior = Mathf.Max(maior, L.Sum() * esc); }
  return $"skin {sk.id} modelo {sk.modeloRef} rabiola='{p.rabiola}' tail={pipa.tail} fator={cf.FatorComprimento:F3} cauda maior={maior:F2} m cadeias={lista.Count} pipa=({pipa.position.x:F1};{pipa.position.y:F1};{pipa.position.z:F1}) estado={pipa.state}"; } }
