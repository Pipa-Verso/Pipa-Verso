using UnityEngine;
using PipaVerse;
public static class Script
{
    public static string Run()
    {
        var j = Object.FindFirstObjectByType<Jogador>();
        var an = Object.FindFirstObjectByType<PipaVerse.Avatares.AvatarJogador>().AnimatorVisivel; var p = j.personagem;
        var inicio = new Vector3(1000, 20, 1000); var pos0 = j.Posicao;
        var raiz = new GameObject("T"); var chao = GameObject.CreatePrimitive(PrimitiveType.Cube); chao.transform.SetParent(raiz.transform); chao.transform.position = inicio + new Vector3(0, -0.5f, 0); chao.transform.localScale = new Vector3(30, 1, 30);
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube); box.transform.SetParent(raiz.transform); box.transform.localScale = new Vector3(1.2f, 2.1f, 2.5f); box.transform.position = inicio + new Vector3(0, 1.05f, 1.8f);
        j.Teleportar(inicio + Vector3.up * 0.02f); j.facing = 0; j.transform.rotation = Tri.Rot(0); j.grounded = true; p.TocarAgora("idle_peso"); Physics.SyncTransforms();
        j.PassoFixo(1 / 60f, new Intencao { jump = true });
        string r = "esc=" + j.Escalando + " anim=" + p.Animacao + " ; ";
        var fGraph = typeof(Personagem).GetField("graph", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        for (int n = 1; n <= 60; n++)
        {
            j.PassoFixo(1 / 60f, new Intencao()); j.Animar(1 / 60f, AcaoPipa.Nenhuma, null); p.Avancar(1 / 60f);
            if (n % 12 == 0)
            {
                var mao = j.transform.InverseTransformPoint(an.GetBoneTransform(HumanBodyBones.RightHand).position);
                var g = (UnityEngine.Playables.PlayableGraph)fGraph.GetValue(p);
                r += $"n{n} anim={p.Animacao} t={p.Tempo:F2} mao.y={mao.y:F2} animEnabled={an.enabled} graphOut={g.GetOutputCount()} animCtrl={(an.runtimeAnimatorController != null)} ; ";
            }
        }
        while (j.Escalando) j.PassoFixo(1 / 60f, new Intencao());
        j.Teleportar(pos0); Object.DestroyImmediate(raiz);
        return r;
    }
}
