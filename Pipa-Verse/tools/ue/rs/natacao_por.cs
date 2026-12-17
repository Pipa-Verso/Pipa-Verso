using UnityEngine; using System.Linq;
public static class Script {
    public static string Run() {
        if (!Application.isPlaying) return "ERRO: fora do Play";
        var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
        var alvo = new Vector3(-112f, 0f, -232f); float? ag = PipaVerse.AguaMundo.Nivel(alvo);
        if (ag == null) return "ERRO: sem agua no centro do lago";
        j.Teleportar(new Vector3(alvo.x, ag.Value - 1.0f, alvo.z));
        return $"teleportado para {alvo} agua={ag:F2}";
    }
}
