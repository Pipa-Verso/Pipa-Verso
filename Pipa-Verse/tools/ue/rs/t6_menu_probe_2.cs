using UnityEngine;
using UnityEngine.SceneManagement;

public static class Script
{
    public static object Run()
    {
        var path = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t6_pipas/cidade_menu_probe_2.png";
        ScreenCapture.CaptureScreenshot(path);
        return $"captured={path} scene={SceneManager.GetActiveScene().name}";
    }
}
