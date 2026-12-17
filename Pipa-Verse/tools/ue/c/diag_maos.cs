using UnityEngine;
using PipaVerse;
public static class Script
{
    static string F(Newtonsoft.Json.Linq.JToken a) => $"({(float)a[0]:F2},{(float)a[1]:F2},{(float)a[2] - 0.45f:F2})";
    public static string Run()
    {
        var j = Object.FindFirstObjectByType<Jogador>();
        var an = Object.FindFirstObjectByType<PipaVerse.Avatares.AvatarJogador>().AnimatorVisivel; var p = j.personagem;
        string r = "";
        foreach (var clipe in new[] { "travessia_135", "travessia_200" })
        {
            var js = Newtonsoft.Json.Linq.JObject.Parse(Resources.Load<TextAsset>("Travessia/" + clipe + "_meta").text); var traj = js["traj"];
            int n = ((Newtonsoft.Json.Linq.JArray)traj).Count;
            for (int q = 0; q < n; q += n / 8)
            {
                p.Tocar(clipe, 0f, 0f); p.DefinirTempo(q / 30f); p.Avancar(0f);
                var mao = j.transform.InverseTransformPoint(an.GetBoneTransform(HumanBodyBones.RightHand).position);
                var hip = j.transform.InverseTransformPoint(an.GetBoneTransform(HumanBodyBones.Hips).position);
                r += $"{clipe} q{q}: hip={hip.x:F2},{hip.y:F2},{hip.z:F2} meta={F(traj[q]["quadril"])} maoD={mao.x:F2},{mao.y:F2},{mao.z:F2} meta={F(traj[q]["maoD"])} ; ";
            }
        }
        p.TocarAgora("idle_peso");
        return r;
    }
}
