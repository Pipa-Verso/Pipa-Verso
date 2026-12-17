var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem jogo";
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
var t = typeof(PipaVerse.Jogo);
object tela = t.GetField("tela", bf).GetValue(j);
var hud = t.GetField("hud", bf).GetValue(j) as PipaVerse.UI.HudUI;
var a = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Avatares.AvatarJogador>();
var tc = j.GetComponent<PipaVerse.Demo.TelaCarregando>();
var mi = j.GetComponent<PipaVerse.Demo.MenuInicial>();
return "tela=" + tela + " avatar=" + (a != null && a.Pronto) + " npcs=" + PipaVerse.Avatares.NpcsGenies.Prontos + "/" + PipaVerse.Avatares.NpcsGenies.Total + " hud=" + (hud != null && hud.canvas.enabled) + " carregando=" + (tc != null && tc.Aberta) + " menu=" + (mi != null && mi.Aberto) + " gps=" + (t.GetField("gps", bf).GetValue(j) != null) + " cutscene=" + (UnityEngine.GameObject.Find("Cutscene1") != null);
