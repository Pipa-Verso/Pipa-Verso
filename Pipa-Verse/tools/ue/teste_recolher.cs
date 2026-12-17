// Recolher a pipa (05/10): solta a pipa, espera ela subir, recolhe; grava a direção do corpo (não pode girar),
// a animação, e as mãos em relação ao carretel com manivela no referencial do corpo (esperado do Blender, q0:
// mão esq. dir -0,084 fr -0,052 cima +0,068; mão dir. dir +0,084 fr -0,050 cima +0,100).
var jogo = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
var T = typeof(PipaVerse.Jogo); var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var pipa = (PipaVerse.Pipa)T.GetField("pipa", BF).GetValue(jogo);
var av = (PipaVerse.Avatares.AvatarJogador)T.GetField("avatarJogador", BF).GetValue(jogo);
if (av == null || !av.Pronto) return "avatar não pronto";
var sb = new System.Text.StringBuilder();
System.Collections.IEnumerator Rec()
{
    pipa.Lancar(j.PosicaoMao()); T.GetField("empinando", BF).SetValue(jogo, true);
    yield return new UnityEngine.WaitForSeconds(6f);
    sb.AppendLine($"pipa estado={pipa.state} dist={UnityEngine.Vector3.Distance(pipa.position, j.Posicao):F1}");
    pipa.Recolher();
    float t0 = UnityEngine.Time.time, ult = -1;
    var an = av.AnimatorVisivel; var raiz = av.Raiz;
    while (UnityEngine.Time.time - t0 < 8f && pipa.state == PipaVerse.EstadoPipa.Recolhendo)
    {
        float t = UnityEngine.Time.time - t0;
        if (t < 2f) pipa.lineLength = UnityEngine.Mathf.Max(pipa.lineLength, 12f);   // segura a linha comprida para medir a pose estável
        if (t - ult > 0.05f)
        {
            ult = t;
            var car = UnityEngine.GameObject.Find("carretel_manivela");
            string mao = "";
            if (car != null && car.activeInHierarchy)
            {
                foreach (var (nome, osso) in new[] { ("E", UnityEngine.HumanBodyBones.LeftHand), ("D", UnityEngine.HumanBodyBones.RightHand) })
                {
                    var d = an.GetBoneTransform(osso).position - car.transform.position;
                    mao += $" {nome}(dir {UnityEngine.Vector3.Dot(d, raiz.right):F3} fr {UnityEngine.Vector3.Dot(d, raiz.forward):F3} cima {UnityEngine.Vector3.Dot(d, raiz.up):F3})";
                }
            }
            sb.AppendLine($"{t:F2} pose={j.PoseClipe}:{j.PoseQuadro:F1} peso={j.PosePeso:F2} anim={j.personagem.Animacao} yaw={j.transform.eulerAngles.y:F1} raizYaw={raiz.eulerAngles.y:F1} car={(car != null && car.activeInHierarchy)}{mao} pipaDist={UnityEngine.Vector3.Distance(pipa.position, j.Posicao):F1}");
        }
        yield return null;
    }
    sb.AppendLine("fim estado=" + pipa.state);
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/log_recolher.txt", sb.ToString());
}
j.StartCoroutine(Rec());
return "ok";
