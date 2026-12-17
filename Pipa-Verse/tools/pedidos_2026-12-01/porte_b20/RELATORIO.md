# Porte b20 → projeto (02/12/2026)

**Status: APLICADO (copiado/editado no Assets com o Unity fechado; símbolos conferidos por grep; chaves/parênteses balanceados).**
Sem editor, sem compilar, sem Play, sem rs.sh (regra nova do coordenador, lei 02/12). Sem commit.

Origem: `D:\Pipa Verse\PipaVerse-Web\Assets\PipaVerse\Scripts` (correções do b20, "01/12/2026 (bug N)").
Destino: `D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts`.
Cópias de antes (como estavam no disco antes de eu mexer): `tools/pedidos_2026-12-01/porte_b20/antes/`.

## Arquivos alterados (lista exata)
1. `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/NavegacaoNpc.cs`
2. `PipaVerse-Unity63/Assets/PipaVerse/Scripts/PesNoChao.cs`
3. `PipaVerse-Unity63/Assets/PipaVerse/Scripts/JogoPrologo.cs`
4. `PipaVerse-Unity63/Assets/PipaVerse/Scripts/JogoPrologoCarretel.cs`
5. `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Jogo.cs` (só a linha da cabeça, bug 9)
6. `PipaVerse-Unity63/Assets/PipaVerse/Scripts/JogoCenasLoja.cs` (1 linha)
7. `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Basquete/CorpoNpcBasquete.cs`
8. `PipaVerse-Unity63/Assets/PipaVerse/Scripts/EmpinarComoJogador.cs` (1 linha)
9. este relatório.

## O que juntou

### 1. NavegacaoNpc.cs — item 06 (A/B/C) + b20 "bug 7, ninguém desliza"
Mantido todo o item 06: `PararAgente()` (isStopped + velocidade zero), `AnimarPelaVelocidade` com histerese (0,15/0,25 m/s, 0,3 s)
em TODOS os ramos, `Seguindo` (acompanhante não entra no "chegou").
Trazido da Web: `VelocidadeReal`/`MedirVelocidadeReal` (chamado no início do Update), `OnEnable`, `CORRER_ACIMA` (2,8 m/s) +
`LimiteCorrer`, `TocarAndar`, `Diagnostico` (desligado por padrão, `PersonagemMovel.DIAG_DESLIZE`) em cada ramo, e o ramo de fuga
da Web (velocidade = max(agente, real); andar→correr pelo limite fixo × escala).
**Onde as duas resolvem a mesma coisa (uma lógica só):** o `TocarParado` da b20 (parado mas empurrado → anda) e o
`AnimarPelaVelocidade` do item 06 faziam o mesmo trabalho. Ficou só o `AnimarPelaVelocidade`, agora com
`vel = max(|ag.velocity|, vReal)`: parado e empurrado pelo desvio dos outros agentes o agente diz ~0, o deslocamento real não —
então as pernas andam (o que a b20 queria), com a histerese do item 06 (sem trocar de clipe a cada 0,2 s). O andar é tocado pelo
`TocarAndar` (mesma fórmula de ritmo do item 06). `TocarParado` não existe no projeto (não há duas lógicas).
Resolve o erro de `CorpoNpcBasquete.cs` (usa `NavegacaoNpc.CORRER_ACIMA`).

### 2. PesNoChao.cs — item 07 + b20 (escada de agarrar)
As duas zeram a memória do IK quando ele volta a ligar. Mantido o item 07 (desligado = esquece chão/apoio/normais; `religar`;
`NaFaixa`; joelho ≤ 140°). Da b20 (`Religar()`) entrou o que o item 07 não fazia, DENTRO do mesmo `if (religar)`:
`chaoE = chaoD = raiz.position.y` e `cacheOk[0..3] = false` (cache das sondas do piso, ex.: topo da laje 3 m acima).
Não entrou a função `Religar()` nem o gatilho `peso <= 0 && alvoPeso > 0` (seria a mesma coisa em paralelo).

### 3. JogoPrologo.cs — itens 04/05 + b20 "bug 9" (quarto só em 3ª pessoa, cabeça nunca some)
Merge de 3 vias (base = HEAD, projeto = itens 04/05, Web = bug 9; HEAD→Web só tem o bug 9). Um conflito, resolvido à mão:
fica `EntrarSalaPrologo("prologo_crianca")` (quarto único do item 05) + a câmera de 3ª pessoa do bug 9
(`rig.primeiraPessoa = false; rig.distancia = 2; rig.pitch = PITCH_QUARTO_PROLOGO`). Nada do quarto do adulto voltou:
a constante `PITCH_QUARTO_ADULTO` da Web foi renomeada `PITCH_QUARTO_PROLOGO` e os comentários "adulto e criança" ajustados;
`Interior_prologo_adulto` só aparece no `TesteQuartoUnico` do item 05 (que confere que ele NÃO existe).
Entrou: câmera por cima do ombro (`CameraOmbro`, `AcharCabecaFoto`, `AcharOssosOmbro`, …), `EncerrarCameraOmbro`,
`TerceiraPessoaNoQuarto`, `CameraNoQuarto()`, saída suave do campo de visão; saiu (substituído = apagado) a câmera nos olhos e o
`EsconderCabeca/MostrarCabeca` do Prólogo. Mantidos: `cena2Comecou`, `IrParaCidadeDoQuarto(destino)`, `ColocarNaCalcadaDeCasa`,
testes do quarto único, lâmpadas (item 05).

### 4. JogoPrologoCarretel.cs — bug 9
Câmera do carretel por cima do ombro (`CameraOmbro`, `raioCarretel`), `EncerrarCameraOmbro` no `SoltarCarretel`. Mantidos os 2
comentários do item 05 (quarto único; "o quarto não troca").

### 5. Jogo.cs — bug 9
`avatarJogador.EsconderCabeca(!corpoVisivel)` (antes `|| CorpoNaFoto`, que escondia a cabeça na foto/carretel). O resto da Web já
estava (escada `intent.frente`, já posto por outra sessão às 10:04); item 01 e Modo Online intactos.

### 6. JogoCenasLoja.cs
`if (CameraNoQuarto()) return;` (Web). Alguém tinha voltado a linha para `CameraNaFoto()` para compilar; com isso o
`TerceiraPessoaNoQuarto` nunca rodava (bug 9 pela metade). Agora `CameraNoQuarto` existe (JogoPrologo.cs).

### 7. CorpoNpcBasquete.cs
Às 10:05 outra sessão tinha posto uma constante local `CORRER_ACIMA = 2.8f` (contorno). Apagada: volta a usar
`NavegacaoNpc.CORRER_ACIMA` (um valor só, como na Web).

### 8. EmpinarComoJogador.cs — item 14 + bug 7
O item 14 trocou a linha das pernas para `alvo != null && pernasAndam` e perdeu o `|| andandoPeloCorpo` da b20 (molecada
empurrada deslizando na pose da pipa). Ficou `(alvo != null || andandoPeloCorpo) && pernasAndam` — o item 14 inteiro mantido.

## Comparação de TODOS os .cs (projeto × Web)
`diff -rq` + para cada linha da Web com "01/12" ou "(bug N)", procurar a mesma linha no projeto. Sobram só estas, todas
juntadas de outro jeito acima (explicado): EmpinarComoJogador (linha das pernas, agora com `alvo != null`), Jogo.cs (comentário
reescrito), JogoPrologo (3 comentários/nomes "adulto"), NavegacaoNpc (`TocarParado` → `AnimarPelaVelocidade`), PesNoChao
(`Religar()` → bloco `religar`).
Os demais arquivos que diferem da Web diferem por trabalho MAIS NOVO do projeto (Modo Online do commit b354ffb07, itens 01/04/05/
08/14): EstadoDemo, Inventario*, MenuInicial, Missao (tem o bug 12), TelaAbertura, JogoDemo, JogoMarcadores, JogoReu, FiosLod
(L08 manteve o bug 6: cortados/aposentados/SemRamais), CameraRig, CarretelNaMao, MaosPipaPrimeiraPessoa, Equipamento,
JogoEquipamento, JogoGuardaRoupa, etc. Nenhum arquivo citado nos RELATORIO.md dos itens ficou idêntico à Web (nenhum trabalho de
hoje foi sobrescrito pela cópia das 09:49).

## Conferência por código (sem compilar)
- Chaves/parênteses/colchetes balanceados (fora de comentários e strings) nos 8 arquivos: 0/0/0 (mesmo resultado dos da Web).
- Símbolos: `CameraNoQuarto`, `CameraOmbro`, `AcharCabecaFoto`, `TerceiraPessoaNoQuarto`, `EncerrarCameraOmbro` definidos 1× nos
  `partial class Jogo`; campos (`fovAntesOmbro`, `camOmbroTem`, `camFotoFov`, `raioCarretel`, `PITCH_QUARTO_PROLOGO`, `nearAntes`…)
  declarados 1×; usados de fora e existentes: `CameraInterior.Prender`, `Tri.MascaraCamera`, `CameraRig.Update(float,Vector3,Vector3?)`,
  `NoQuartoDoPrologo` (JogoPrologoInstrucao.cs), `Jogador.Posicao`, `AvatarJogador.EsconderCabeca(bool)`,
  `Personagem.Animator/ClipeReal/Animacao`, `PersonagemMovel.VEL_ANDA/DIAG_DESLIZE/DIAG_RAIO/RITMO_*`, `NavegacaoNpc.CORRER_ACIMA`
  (namespace PipaVerse, visível de PipaVerse.Quadras).
- Apagados e sem uso em nenhum .cs: `olhoLocal`, `olhoLocalCarretel`, `camFotoTem`, `camCarTem/camCarRot`, `MostrarCabeca`,
  `EsconderCabeca()` do Prólogo, `CAM_FOTO_*`, `CAR_GUINADA`, `camFotoBase`, `camFotoRecuo`.
- Falta a compilação de verdade no editor (só com a ordem do Eduardo / coordenador).
