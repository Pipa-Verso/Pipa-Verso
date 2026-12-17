// T3 CORRETOR: saldo no estado do jogo (EstadoDemo carregado na memória: online/offline) + cena + modo.
using System.Reflection; using UnityEngine;
public static class Script { public static string Run(){ var s=new System.Text.StringBuilder(); s.Append("cena=").Append(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name).Append(" modo=").Append(PipaVerse.ModoJogo.Atual);
  var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); if(j!=null){ var e=(PipaVerse.Demo.EstadoDemo)typeof(PipaVerse.Jogo).GetField("estado",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).GetValue(j); if(e!=null) s.Append($" jogo.coins={e.reeloCoins} rubis={e.reeloRubis} nome={e.nome}"); }
  s.Append(" jogador=").Append(Object.FindFirstObjectByType<PipaVerse.Jogador>()?.transform.position);
  return s.ToString(); } }
