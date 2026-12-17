// 16/10/2026: escolhe o item @ARG@ (índice) da grade aberta e devolve nome/estado/botões
using System.Reflection; using UnityEngine; using System.Collections.Generic;
public static class Script { public static string Run() {
  var inv = Object.FindFirstObjectByType<PipaVerse.Demo.Inventario>(); var T = typeof(PipaVerse.Demo.Inventario); var F = BindingFlags.Instance | BindingFlags.NonPublic;
  var itens = (List<PipaVerse.Demo.Catalogo.Item>)T.GetMethod("Itens", F).Invoke(inv, null);
  int i = int.Parse("@ARG@"); if (i >= itens.Count) return $"só {itens.Count} itens";
  T.GetMethod("Selecionar", F).Invoke(inv, new object[] { itens[i] });
  string Tx(string n) => ((UnityEngine.UI.Text)T.GetField(n, F).GetValue(inv)).text;
  var b2 = (UnityEngine.UI.Button)T.GetField("acao2", F).GetValue(inv); var b1 = (UnityEngine.UI.Button)T.GetField("acao", F).GetValue(inv);
  return $"{itens.Count} itens | {itens[i].nome} | {Tx("estadoSel")} | [{Tx("acaoTexto")}{(b1.interactable ? "" : " off")}] [{(b2.gameObject.activeSelf ? Tx("acao2Texto") + (b2.interactable ? "" : " off") : "-")}] | {Tx("descSel")}"; } }
