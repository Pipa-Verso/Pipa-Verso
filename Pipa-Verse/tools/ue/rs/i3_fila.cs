using UnityEngine;
public static class Script { public static string Run() => $"t={Time.time:F1} ts={Time.timeScale} fila pend={PipaVerse.FilaCarga.Pendentes} feitos={PipaVerse.FilaCarga.Feitos} deslig={PipaVerse.FilaCarga.Desligada} exec={Object.FindFirstObjectByType<PipaVerse.FilaCargaExecutor>()!=null}"; }
