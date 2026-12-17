// T7 13/12: porta do quarto do jogador. ARG "ir": põe o jogador em cima do ponto "E sair para a rua" (Interativo criado por
// JogoQuarto.InterativoEm("Porta"), nome interativo_quarto_Porta; o baú também fica no alcance, por isso em cima) e diz o que o
// Interativos.MaisProximo escolhe. ARG "acionar": chama o mesmo aoInteragir que o E chama (JogoDemo.cs:1409), se o E não pegou.
using System.Reflection; using UnityEngine; using UnityEngine.SceneManagement;
public static class Script { const string ARG = "@ARG@"; public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
  var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(j);
  PipaVerse.Demo.Interativo p = null; string todos = "";
  foreach (var i in PipaVerse.Demo.Interativo.Todos) if (i != null) { todos += i.name + "(" + i.rotulo + ") "; if (i.rotulo == "sair para a rua" || i.name == "interativo_quarto_Porta") p = i; }
  if (p == null) return "sem a porta; interativos: " + todos + " cena=" + SceneManager.GetActiveScene().name;
  if (ARG == "acionar") { p.aoInteragir?.Invoke(); return "porta acionada pelo aoInteragir (cena " + SceneManager.GetActiveScene().name + ")"; }
  var alvo = new Vector3(p.transform.position.x, jog.transform.position.y, p.transform.position.z);
  jog.Teleportar(alvo);
  var perto = PipaVerse.Demo.Interativos.MaisProximo(alvo);
  return $"jogador {alvo:F2} na porta {p.transform.position:F2}; mais perto={(perto != null ? perto.rotulo : "nenhum")} cena={SceneManager.GetActiveScene().name}"; } }
