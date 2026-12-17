using UnityEngine; using PipaVerse;
public static class Script { public static string Run() { var j = Object.FindFirstObjectByType<Jogador>(); var pl = j.GetComponent<Planador>();
  return $"chão={j.grounded} ativo={pl.Ativo} fala há {Time.time - PipaVerse.Demo.Dialogo.UltimaFala:0.0} s y={j.transform.position.y:0.00} congelado={j.congelado} pads={UnityEngine.InputSystem.Gamepad.all.Count}"; } }
