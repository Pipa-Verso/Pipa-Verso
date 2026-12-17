// compara ossos no jogo x Blender no recolher: posição de cada osso no referencial da pose (dir, cima, frente)
var jogo = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
var T = typeof(PipaVerse.Jogo); var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var pipa = (PipaVerse.Pipa)T.GetField("pipa", BF).GetValue(jogo);
var av = (PipaVerse.Avatares.AvatarJogador)T.GetField("avatarJogador", BF).GetValue(jogo);
var an = av.AnimatorVisivel;
var sb = new System.Text.StringBuilder();
System.Collections.IEnumerator Rec()
{
    pipa.Lancar(j.PosicaoMao()); T.GetField("empinando", BF).SetValue(jogo, true);
    yield return new UnityEngine.WaitForSeconds(5f);
    pipa.Recolher();
    float t0 = UnityEngine.Time.time; int n = 0;
    while (UnityEngine.Time.time - t0 < 2f)
    {
        pipa.lineLength = UnityEngine.Mathf.Max(pipa.lineLength, 12f);
        yield return new UnityEngine.WaitForEndOfFrame();
        if (UnityEngine.Time.time - t0 > 0.6f && n < 4 && j.PosePeso > 0.99f)
        {
            n++;
            var R = UnityEngine.Quaternion.Inverse(j.PoseRot); var O = j.PoseOrigem;
            sb.Append($"q={j.PoseQuadro:F2}");
            foreach (var h in new[] { UnityEngine.HumanBodyBones.Hips, UnityEngine.HumanBodyBones.Chest, UnityEngine.HumanBodyBones.LeftUpperArm, UnityEngine.HumanBodyBones.LeftLowerArm, UnityEngine.HumanBodyBones.LeftHand, UnityEngine.HumanBodyBones.RightUpperArm, UnityEngine.HumanBodyBones.RightLowerArm, UnityEngine.HumanBodyBones.RightHand })
            {
                var tr = an.GetBoneTransform(h); if (tr == null) continue;
                var v = R * (tr.position - O);
                sb.Append($" {tr.name}({v.x:F3},{v.y:F3},{v.z:F3})");
            }
            sb.AppendLine();
            yield return new UnityEngine.WaitForSeconds(0.13f);
        }
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/log_ossos.txt", sb.ToString());
}
j.StartCoroutine(Rec());
return "ok";
