p = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Editor\ExportarGodot\ExportarGodotAvatar.cs"
s = open(p, encoding="utf-8").read()
velho = 'Directory.GetFiles("Assets/PipaVerse", pa, SearchOption.AllDirectories)'
novo = ('PASTAS_MODELOS.SelectMany(d => Directory.Exists(d) ? Directory.GetFiles(d, pa, SearchOption.AllDirectories) : new string[0])'
        '.Where(f => new FileInfo(f).Length < 60L * 1024 * 1024)')
n = s.count(velho)
s = s.replace(velho, novo)
if "PASTAS_MODELOS" not in s.split(novo)[0]:
    s = s.replace("        const float FPS_CLIPE = 30f;",
                  "        const float FPS_CLIPE = 30f;\n"
                  "        // 29/11: só pastas de personagem/animação (os prédios gigantes do centro estouram o alocador do Unity)\n"
                  "        static readonly string[] PASTAS_MODELOS = { \"Assets/PipaVerse/Personagens\", \"Assets/PipaVerse/Animacoes\", \"Assets/PipaVerse/Resources\" };", 1)
open(p, "w", encoding="utf-8").write(s)
print("trocados:", n)
