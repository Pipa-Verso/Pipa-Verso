// 11/11/2026 item 14: lista as malhas que o ajuste da capa (CapaBarbeiroGravada.IniciarAjuste) usaria agora, com a peça de cima tirada
using UnityEngine; using System.Reflection; using System.Linq; using System.Text;
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var av = typeof(PipaVerse.Jogo).GetField("avatarJogador", bf).GetValue(j);
    var anim = (Animator)av.GetType().GetProperty("AnimatorVisivel").GetValue(av);
    var pescoco = anim.GetBoneTransform(HumanBodyBones.Neck);
    var pose = pescoco.GetComponentInParent<PipaVerse.PoseCalculadaGenies>();
    var raiz = pose != null ? pose.transform : anim.transform;
    var montado = raiz.GetComponentInChildren<PipaVerse.AvatarProprio.AvatarMontado>(true);
    bool tirar = montado != null && !(bool)typeof(PipaVerse.AvatarProprio.AvatarMontado).GetField("semCima", bf).GetValue(montado);
    if (tirar) montado.TirarCima(true);
    var sb = new StringBuilder($"raiz={raiz.name} pose={(pose != null)} montado={(montado != null)} escala={raiz.lossyScale} pecas=[{string.Join("; ", montado != null ? montado.pecas.ToArray() : new string[0])}]\n");
    var baked = new Mesh();
    foreach (var smr in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(false))
    {
        if (!smr.enabled || !smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;
        string papel = null; if (montado != null) montado.papeis.TryGetValue(smr, out papel);
        smr.BakeMesh(baked, true);
        var m = smr.sharedMesh;
        int nul = smr.bones.Count(b => b == null);
        sb.AppendLine($"{smr.transform.parent?.name}/{smr.name} papel={papel} malha={m.name} v={m.vertexCount} bakedV={baked.vertexCount} tri={m.triangles.Length / 3} sub={m.subMeshCount} ossos={smr.bones.Length} nulos={nul} bw={m.boneWeights.Length} bounds={smr.bounds.center}/{smr.bounds.size} escalaT={smr.transform.lossyScale}");
    }
    Object.Destroy(baked);
    if (tirar) montado.TirarCima(false);
    return sb.ToString();
} }
