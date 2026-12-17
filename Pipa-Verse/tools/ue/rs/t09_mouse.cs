// t09: em Play, trava o cursor (some o cartão "Clique para jogar" para a foto)
using UnityEngine; public static class Script { public static string Run() { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; return "cursor " + Cursor.lockState; } }
