var sb = new System.Text.StringBuilder();
foreach (var n in new[] { "mochila_azul_laranja", "mochila_montblank", "mochila_converse", "mochila_kawaii", "mochila_liderpapel", "mochila_bat" })
{
    var g = UnityEngine.Resources.Load<UnityEngine.GameObject>("MochilasGenies/" + n);
    if (g == null) { sb.Append(n + " FALTA | "); continue; }
    var smr = g.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true);
    sb.Append($"{n}: smr={smr.Length} ossos={(smr.Length > 0 ? smr[0].bones.Length : 0)} raiz={(smr.Length > 0 && smr[0].rootBone != null ? smr[0].rootBone.name : "-")} | ");
}
return sb.ToString();
