using UnityEngine;
public static class Script { public static string Run() => $"lockState={Cursor.lockState} foco={Application.isFocused} visible={Cursor.visible}"; }
