"""Gera PipaVerse-Godot/scripts/nucleo/boot.gd — o autoload "Boot" que substitui os [RuntimeInitializeOnLoadMethod] do Unity.
1) preload de TODO script com `func _static_init` (carregar a classe dispara o _static_init, que é onde os portes registram
   seus iniciadores em TelaAbertura.RegistrarIniciador / criam nós na raiz).
2) chamadas explícitas das funções de início que os portes deixaram públicas (lista INICIOS abaixo; só entram as que existem).
Rodar de novo sempre que um lote novo entrar: python tools/godot/gerar_boot.py"""
import os, re
G = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Godot"
S = os.path.join(G, "scripts")

# (fase, arquivo relativo a scripts/, classe, função) — fase: 0 SubsystemRegistration/BeforeSceneLoad, 1 AfterSceneLoad
INICIOS = [
    (0, "demo/reinicio_menu.gd", "ReinicioMenu", "AoIniciarProcesso"),
    (0, "jogo_raiz/teste_quarto.gd", "TesteQuarto", "Iniciar"),
    (0, "jogo_raiz/teste_guarda_roupa.gd", "TesteGuardaRoupa", "Iniciar"),
    (1, "jogo_raiz/embaixo_dagua.gd", "EmbaixoDagua", "Criar"),
    (1, "jogo_raiz/dica_pipa_ceu_gancho.gd", "DicaPipaCeuGancho", "Iniciar"),
    (1, "gta4/corpo/gatilhos_corpo.gd", "GatilhosCorpo", "Iniciar"),
]

estaticos = []
for dp, dn, fn in os.walk(S):
    for f in sorted(fn):
        if f.endswith(".gd") and f != "boot.gd":
            p = os.path.join(dp, f)
            if re.search(r"^\s*static func _static_init\s*\(", open(p, encoding="utf-8", errors="replace").read(), re.M):
                estaticos.append(os.path.relpath(p, S).replace("\\", "/"))

def tem_funcao(rel, func):
    p = os.path.join(S, rel)
    return os.path.exists(p) and re.search(r"^\s*static func " + re.escape(func) + r"\s*\(", open(p, encoding="utf-8").read(), re.M)

linhas = ['extends Node',
          '## GERADO por tools/godot/gerar_boot.py — não editar à mão.',
          '## Autoload "Boot": faz o papel dos [RuntimeInitializeOnLoadMethod] do Unity (os sistemas que se criavam sozinhos).',
          '', '## Scripts com _static_init: carregar a classe já dispara o registro dela.',
          'const ESTATICOS := [']
linhas += [f'\tpreload("res://scripts/{r}"),' for r in estaticos]
linhas += [']', '']
fase0 = [(c, f, r) for fa, r, c, f in INICIOS if fa == 0 and tem_funcao(r, f)]
fase1 = [(c, f, r) for fa, r, c, f in INICIOS if fa == 1 and tem_funcao(r, f)]
linhas += ['', 'func _ready() -> void:',
           '\t# SubsystemRegistration / BeforeSceneLoad: antes da 1ª cena']
linhas += [f'\tpreload("res://scripts/{r}").{f}()   # {c}' for c, f, r in fase0] or ['\tpass']
linhas += ['\t# AfterSceneLoad: depois que a 1ª cena entrou na árvore', '\t_depois_da_cena.call_deferred()', '',
           '', 'func _depois_da_cena() -> void:']
linhas += [f'\tpreload("res://scripts/{r}").{f}()   # {c}' for c, f, r in fase1] or ['\tpass']
open(os.path.join(S, "nucleo", "boot.gd"), "w", encoding="utf-8").write("\n".join(linhas) + "\n")
faltam = [(c, f) for fa, r, c, f in INICIOS if not tem_funcao(r, f)]
print(f"boot.gd: {len(estaticos)} scripts com _static_init, {len(fase0)} inícios antes da cena, {len(fase1)} depois; faltam: {faltam}")
