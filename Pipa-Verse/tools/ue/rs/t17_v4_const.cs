using PipaVerse.Demo;
public static class Script {
  public static string Run() => $"DIST_PLANO={EspacoPipas.DIST_PLANO} DIST_MIN={EspacoPipas.DIST_MIN} LINHA_USO_MAX={EspacoPipas.LINHA_USO_MAX} ALTURA_MAX={EspacoPipas.ALTURA_MAX} LINHA_NPC={EspacoPipas.LINHA_NPC} play={UnityEditor.EditorApplication.isPlaying}";
}
