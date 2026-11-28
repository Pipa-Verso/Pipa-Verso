#if UNITY_EDITOR
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace PipaVerse.EditorTools
{
    /// <summary>
    /// Prefabs dos carros para o PovoarCidade (05/10/2026). Copiar os carros da cena não
    /// serve: a cena tem static batching, e a cópia leva a malha combinada (o carro saía
    /// "explodido"). Aqui cada modelo glTF é normalizado do mesmo jeito do
    /// ImportadorCenario (comprimento real, base no chão, centrado) e salvo em
    /// Resources/Povoamento/Carros/&lt;modelo&gt;.prefab, com uma caixa de colisão.
    /// </summary>
    public static class PrefabsCarros
    {
        const string Pasta = "Assets/PipaVerse/Resources/Povoamento/Carros";
        static readonly (string modelo, float comprimento)[] Carros =
        {
            ("fusca", 4.05f), ("voyage", 4.2f), ("chevette", 4.15f), ("suv", 4.5f), ("onibus", 12.2f), ("caminhao", 6.4f),
        };

        public static string Gerar()
        {
            Directory.CreateDirectory(Pasta);
            var normalizado = typeof(PipaVerse.Editor.ImportadorCenario).GetMethod("Normalizado", BindingFlags.NonPublic | BindingFlags.Static);
            var relato = "";
            foreach (var (modelo, compr) in Carros)
            {
                var go = (GameObject)normalizado.Invoke(null, new object[] { modelo, compr, 0f });
                if (go == null) { relato += modelo + ": sem modelo\n"; continue; }
                var b = new Bounds(go.transform.position, Vector3.zero); bool primeiro = true;
                foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { if (primeiro) { b = r.bounds; primeiro = false; } else b.Encapsulate(r.bounds); }
                var cx = go.AddComponent<BoxCollider>();
                cx.center = go.transform.InverseTransformPoint(b.center);
                var s = go.transform.lossyScale;
                cx.size = new Vector3(b.size.x / s.x, b.size.y / s.y, b.size.z / s.z);
                foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;
                var caminho = $"{Pasta}/{modelo}.prefab";
                PrefabUtility.SaveAsPrefabAsset(go, caminho);
                Object.DestroyImmediate(go);
                relato += $"{modelo}: {b.size.x:F2} x {b.size.y:F2} x {b.size.z:F2} m\n";
            }
            AssetDatabase.SaveAssets();
            return relato;
        }
    }
}
#endif
