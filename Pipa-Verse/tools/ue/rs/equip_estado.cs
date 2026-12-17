// 16/10/2026: estado do equipamento do jogador (pipa, carretel, linha, maior nível, saldos) e da pipa no jogo
using System.Reflection; using UnityEngine; using PipaVerse.Demo;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var est = (EstadoDemo)typeof(PipaVerse.Jogo).GetField("estado", F).GetValue(j); var e = est.equip;
  var p = Equip.PipaEquipada(e); var c = Equip.CarretelEquipado(e); var l = Equip.LinhaNoCarretel(e, c);
  var pipa = (PipaVerse.Pipa)typeof(PipaVerse.Jogo).GetField("pipa", F).GetValue(j);
  Equip.PodeEmpinar(e, out var m);
  return $"pipa={(p == null ? "-" : p.nome + " skin=" + p.skin)} carretel={(c == null ? "-" : c.nivel.ToString())} linha={(l == null ? "-" : l.nivel + "/" + l.metros)} maior={e.maiorNivel} itens={e.itens.Count} bau={Equip.EspacosBau(e)} coins={est.reeloCoins} rubis={est.reeloRubis} | maxLine={pipa.maxLine} forca={pipa.lineStrength:0.00} estab={pipa.stability:0.00} | empina={(m == "" ? "sim" : m)}"; } }
