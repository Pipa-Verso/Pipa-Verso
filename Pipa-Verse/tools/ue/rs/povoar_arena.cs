// 03/11/2026: povoa a praça amarela da Arena (barracas + vendedores, chafariz de chão com crianças, piquenique, gente com cachorro)
// e o Campão da Praça do Vento (piqueniques, cães). Edit mode; salva a ReeloCity. Refazível (apaga a raiz "PovoarArena").
using UnityEngine; using UnityEditor;
public static class Script {
    public static string Run() {
        if (EditorApplication.isPlaying) return "ERRO: em Play (rode em Edit mode)";
        return PipaVerse.Editor.PovoarArena.Executar();
    }
}
