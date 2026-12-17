# PP (06/11/2026): BuildWindows.CenaAbertura põe a cena do quarto do Prólogo na lista (cena da build, não Addressable)
import sys
p = sys.argv[1]; s = open(p, encoding='utf-8', newline='').read()
CR, LF = chr(13), chr(10)
def rep(a, b):
    global s
    for eol in (CR + LF, LF):
        aa, bb = a.replace(LF, eol), b.replace(LF, eol)
        if s.count(aa) == 1: s = s.replace(aa, bb); return
    raise SystemExit('nao achei: ' + a[:80])
rep('''        const string ABERTURA = "Assets/PipaVerse/Cenas/Abertura.unity", CIDADE = "Assets/PipaVerse/Cenas/ReeloCity.unity";''',
    '''        const string ABERTURA = "Assets/PipaVerse/Cenas/Abertura.unity", CIDADE = "Assets/PipaVerse/Cenas/ReeloCity.unity";
        /// <summary>06/11/2026 (agente PP): o quarto do Prólogo é cena própria da build (abre rápido, sem a cidade nem os bundles dela).</summary>
        const string QUARTO = "Assets/PipaVerse/Cenas/Quarto.unity";''')
rep('''            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ABERTURA, true), new EditorBuildSettingsScene(CIDADE, true) };''',
    '''            EditorBuildSettings.scenes = File.Exists(QUARTO)
                ? new[] { new EditorBuildSettingsScene(ABERTURA, true), new EditorBuildSettingsScene(QUARTO, true), new EditorBuildSettingsScene(CIDADE, true) }
                : new[] { new EditorBuildSettingsScene(ABERTURA, true), new EditorBuildSettingsScene(CIDADE, true) };''')
open(p, 'w', encoding='utf-8', newline='').write(s); print('ok build')
