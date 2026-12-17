using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() {
    var g = GameObject.Find("Galinhas").transform.GetChild(0); var an = g.GetComponentInChildren<Animator>(); var sb = new StringBuilder();
    var st = an.GetCurrentAnimatorStateInfo(0);
    sb.AppendLine($"anim em {an.gameObject.name} ctl={an.runtimeAnimatorController?.name} avatar={(an.avatar ? an.avatar.name + " valido=" + an.avatar.isValid : "nenhum")} enabled={an.enabled} playables={an.hasBoundPlayables} culling={an.cullingMode} visivel={g.GetComponentInChildren<SkinnedMeshRenderer>().isVisible}");
    sb.AppendLine($"estado Parada={st.IsName("Parada")} Andar={st.IsName("Andar")} Bicar={st.IsName("Bicar")} t={st.normalizedTime:F2} len={st.length:F2}");
    var osso = g.GetComponentsInChildren<Transform>().First(t => t.name == "cabeca"); sb.AppendLine("cabeca local " + osso.localRotation.eulerAngles);
    return sb.ToString();
} }
