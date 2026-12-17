using UnityEngine; using System.Reflection;
public static class Script { public static string Run(){ var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); var F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public; var t=typeof(PipaVerse.Jogo);
 var jog=(PipaVerse.Jogador)t.GetField("jogador",F).GetValue(j); var en=t.GetField("entrada",F).GetValue(j);
 return $"lock={Cursor.lockState} ptr={en.GetType().GetField("pointerLocked").GetValue(en)} speed={jog.speed:F2} grounded={jog.grounded} andando={t.GetField("dicaCorrerAndando",F)?.GetValue(j)} aprendida={t.GetField("dicaCorrerAprendida",F)?.GetValue(j)} dica={t.GetProperty("DicaAtual",F|BindingFlags.Static)?.GetValue(j)}"; } }
