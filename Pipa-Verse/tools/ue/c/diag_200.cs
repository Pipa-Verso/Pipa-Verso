using UnityEngine;
using PipaVerse;
public static class Script
{
    public static string Run()
    {
        var j = Object.FindFirstObjectByType<Jogador>();
        var av = Object.FindFirstObjectByType<PipaVerse.Avatares.AvatarJogador>();
        var an = av.AnimatorVisivel; var p = j.personagem;
        var ta = Resources.Load<TextAsset>("Travessia/travessia_200_meta");
        var js = Newtonsoft.Json.Linq.JObject.Parse(ta.text); var traj = js["traj"];
        string r = "raiz=" + an.transform.localPosition + " rootRot=" + an.transform.localRotation.eulerAngles + " escala=" + an.transform.lossyScale + " applyRM=" + an.applyRootMotion + "\n";
        foreach (int q in new[] { 0, 10, 16, 25, 35, 49, 70, 117 })
        {
            p.Tocar("travessia_200", 0f, 0f); p.DefinirTempo(q / 30f); p.Avancar(0f);
            var hip = j.transform.InverseTransformPoint(an.GetBoneTransform(HumanBodyBones.Hips).position);
            var mao = j.transform.InverseTransformPoint(an.GetBoneTransform(HumanBodyBones.RightHand).position);
            var pe = j.transform.InverseTransformPoint(an.GetBoneTransform(HumanBodyBones.RightFoot).position);
            r += $"q{q}: hip={hip:F3} meta={traj[q]["quadril"]} | maoD={mao:F3} meta={traj[q]["maoD"]} | peD={pe:F3} meta={traj[q]["peD"]}\n".Replace("\r","").Replace("\n  ","").Replace("  ","");
        }
        p.TocarAgora("idle_peso");
        return r;
    }
}
