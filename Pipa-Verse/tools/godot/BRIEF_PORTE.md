# Tarefa: portar um lote de scripts C# (Unity) do Pipa Verse para GDScript (Godot 4.7.2)

Você porta UM lote de arquivos. Outros agentes portam outros lotes ao mesmo tempo — não toque em nada fora dos seus
caminhos de destino.

## Leia antes de escrever
1. `D:\Pipa Verse\Pipa-Verse\docs\godot\GUIA_PORTE.md` — regras obrigatórias (eixos espelhados em X, Componente,
   mapeamento de API, parciais, Osso/Animador). Leia inteiro.
2. `D:\Pipa Verse\Pipa-Verse\tools\godot\registro_tipos.tsv` — nome (`class_name`) e caminho de destino de CADA tipo.
   Use grep nele para achar o nome GDScript de qualquer tipo C# que seu código referencia.
3. Núcleo já pronto em `D:\Pipa Verse\Pipa-Verse\PipaVerse-Godot\scripts\nucleo\` (componente.gd, u.gd, laco.gd,
   recursos.gd, osso.gd, animador.gd). Leia u.gd e componente.gd.
4. Seu lote: `D:\Pipa Verse\Pipa-Verse\tools\godot\lotes\<LOTE>.txt` (caminhos relativos a
   `D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts\`). Leia cada .cs INTEIRO antes de portar.
   Para entender um tipo de fora do lote, leia o .cs dele (só leitura).

## Escreva
- Para cada tipo de topo dos seus arquivos: o `.gd` (ou `.gdpart` para classes parciais) no `caminho_gd` do registro,
  relativo a `D:\Pipa Verse\Pipa-Verse\PipaVerse-Godot\`. Crie as pastas que faltarem.
- Porte COMPLETO e fiel: toda função, todo número, todo comentário útil. Não resuma, não invente comportamento,
  não deixe `pass`/TODO no lugar de lógica. Se algo não tem equivalente direto, implemente o equivalente mais próximo
  e marque com `# PORTE: <explicação>`.
- Atenção máxima às regras de EIXOS (GUIA §1): cada literal Vector3/Quaternion/Euler, forward/right, Cross,
  SignedAngle, Atan2 de rumo, e a remoção do `-x` nas leituras de JSON do Three.js.
- `[SerializeField]`/públicos configurados em cena → `@export`; campos Vector3 de posição/direção exportados → `const ESPELHAR`.
- Nunca edite nada em `PipaVerse-Unity63` nem nos arquivos de `scripts/nucleo/` (se faltar algo no núcleo, use uma
  função local no seu arquivo e cite no relatório).

## Verifique (obrigatório)
Para cada arquivo seu, rode o verificador de sintaxe do Godot:
`"C:/Program Files/Godot/Godot_v4.7.2-stable_win64_console.exe" --headless --path "D:/Pipa Verse/Pipa-Verse/PipaVerse-Godot" --check-only --script res://<caminho_do_arquivo>.gd`
Para `.gdpart`, verifique depois de rodar `python "D:/Pipa Verse/Pipa-Verse/tools/godot/juntar_parciais.py"` o `.gd` juntado.
Erros de "Could not find type/identifier X" de tipos de OUTROS lotes ainda não portados são esperados — ignore-os.
Erros de sintaxe, indentação, tipo errado ou função inexistente da API do Godot nos SEUS arquivos devem ser corrigidos.
NÃO rode `--import` nem o editor (outros agentes usam o mesmo projeto).

## Relatório final (curto)
- Arquivos escritos (caminho → linhas).
- Trechos aproximados (`# PORTE:`) e por quê.
- Funções que faltaram no núcleo.
- Erros do verificador que restaram e por que são de outros lotes.
