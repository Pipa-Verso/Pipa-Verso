var B = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
var jg = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>(); var T = typeof(PipaVerse.Jogo);
var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
var ponto = new UnityEngine.GameObject("ponto_teste").transform; ponto.SetPositionAndRotation(j.transform.position, j.transform.rotation);
T.GetField("cenaLoja", B).SetValue(jg, "pipas"); T.GetField("cenaPonto", B).SetValue(jg, ponto);
j.congelado = true; j.poseFixa = "idle";
var rot = (System.Collections.IEnumerator)T.GetMethod("SegurarPipa", B).Invoke(jg, null);
jg.StartCoroutine(rot);
T.GetMethod("AoSelecionarNaLoja", B).Invoke(jg, new object[] { PipaVerse.Demo.Catalogo.De("pipa_branca") });
var sb = new System.Text.StringBuilder();
System.Collections.IEnumerator Rec()
{
    for (int k = 0; k < 3; k++)
    {
        yield return new UnityEngine.WaitForSeconds(0.4f);
        yield return new UnityEngine.WaitForEndOfFrame();
        var pipa = (UnityEngine.GameObject)T.GetField("objetoNaMao", B).GetValue(jg);
        var av = jg.GetType().GetField("avatarJogador", B).GetValue(jg) as PipaVerse.Avatares.AvatarJogador;
        var an = av.AnimatorVisivel;
        sb.Append($"t{k}: clipe={j.PoseClipe} q={j.PoseQuadro:F0} pipa={(pipa != null)} ");
        if (pipa != null)
        {
            var tr = pipa.transform;
            foreach (var h in new[] { UnityEngine.HumanBodyBones.LeftHand, UnityEngine.HumanBodyBones.RightHand, UnityEngine.HumanBodyBones.LeftMiddleProximal, UnityEngine.HumanBodyBones.RightMiddleProximal })
            {
                var p = tr.InverseTransformPoint(an.GetBoneTransform(h).position);
                sb.Append($"{h}: x={p.x:F2} y={p.y:F2} z_cm={p.z * tr.lossyScale.z * 100:F1} | ");
            }
            sb.Append($"escala={tr.lossyScale.x:F2} centro_alt={tr.position.y - j.transform.position.y:F2}\n");
        }
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/log_pipa_mao.txt", sb.ToString());
}
jg.StartCoroutine(Rec());
return "ok";
