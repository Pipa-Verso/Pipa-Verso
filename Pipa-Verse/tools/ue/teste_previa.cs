var B = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
var jg = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>(); var T = typeof(PipaVerse.Jogo);
var est = T.GetField("estado", B).GetValue(jg);
string E(string c) => (string)est.GetType().GetField(c).GetValue(est);
string estado() => $"cima={E("roupaCima")} bone={E("bone")} bag={E("bag")} moedas={est.GetType().GetField("reloCoin").GetValue(est)}";
string vistos() { var s = ""; foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsSortMode.None)) if (t.name.StartsWith("roupa_genies_") || t.name.StartsWith("acessorio_bone")) s += t.name.Replace("roupa_genies_", "") + ","; return s; }
var sel = T.GetMethod("AoSelecionarNaLoja", B);
var roupa = jg.roupasGenies[0].id;
var sb = new System.Text.StringBuilder("antes: " + estado() + " [" + vistos() + "]\n");
System.Collections.IEnumerator Rec()
{
    yield return null;
    T.GetField("cenaLoja", B).SetValue(jg, "roupas");
    foreach (var id in new[] { "bone_ny", roupa, "mochila_bat" })
    {
        sel.Invoke(jg, new object[] { PipaVerse.Demo.Catalogo.De(id) });
        yield return null; yield return null;
        sb.AppendLine($"viu {id}: [{vistos()}]");
    }
    sb.AppendLine("estado depois das prévias: " + estado());
    T.GetField("cenaLoja", B).SetValue(jg, null);
    T.GetMethod("LimparPrevia", B).Invoke(jg, null);
    yield return null; yield return null;
    sb.AppendLine("depois de sair: [" + vistos() + "] " + estado());
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/log_previa.txt", sb.ToString());
}
jg.StartCoroutine(Rec());
return "ok";
