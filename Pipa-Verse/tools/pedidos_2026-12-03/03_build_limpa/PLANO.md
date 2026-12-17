# Item 03 do lote de 03/12/2026: plano da compilação limpa

**Pedido do Eduardo:** "Fazer a compilação limpa do jogo para subir no servidor e baixar ele através do launcher."

**Situação:** está tudo PREPARADO, mas nada foi compilado, enviado nem aberto no Unity. A LEI `feedback-nunca-compilar-com-pendencia` manda esperar dois itens:
- item 01: Read/Write dos fios;
- item 02: animações novas da escada, que dependem da aprovação dele no Blender.

Esses dois itens ainda não estão prontos. Quando estiverem, o coordenador cria o arquivo `tools/pedidos_2026-12-03/03_build_limpa/LIBERADO`. Sem esse arquivo, os scripts se recusam a rodar.

---

## 0. O que descobri (e onde procurei)

### Última build: b20, de 01/12

- **Scripts:** `tools/agentes_2026-11-12/build_o12/rodar_b20.sh`, `build20.sh` e `rodar_b20_3.sh`. Log em `b20.log`. Commit c12bd1569.
- **Sequência:**
  1. Com o editor do Unity63 aberto: `web_medir.cs` refaz `tools/web/dependencias.txt`, depois roda `unir_dependencias.py`.
  2. Fecha o editor e roda `limpar_ps_b19.py`.
  3. Roda `sincronizar.py` completo. As ProjectSettings da cópia são guardadas antes e devolvidas depois; só o `NavMeshAreas` vem do original.
  4. Aplica o ícone (i04) e tira da cópia as pipas antigas.
  5. Batch `-buildTarget Win64 -executeMethod PipaVerse.Web.WebOtimizar.Windows` em `D:/Pipa Verse/PipaVerse-Web`.
  6. Faz as conferências.
- **Duração:** de 11:46 a 14:55, cerca de 3 h 10 min de compilação.
- **Resultado:** Succeeded, 0 `error CS`, `GENIES_PACOTE=False`, 1302 setores de hoje.
- **Pasta de saída:** `D:/Pipa Verse/PipaVerse-Web/Build/Windows`. O caminho está fixo em `BuildWindows.cs:21` (`Pasta = "Build/Windows"`). A pasta tinha **8,9 GB**.

### Por que a b20 NÃO era limpa (medi a pasta de saída)

**1. Dois bundles órfãos de 06/11, com 2,44 GB, que o `catalog.bin` não cita.** Ficaram de builds antigas, porque o Unity não esvazia a pasta de saída:
- `cidadecompartilhado_assets_all_027d58b3….bundle`, 1,85 GB;
- `cidadenucleo_scenes_reelocity_709aa8e7….bundle`, 585 MB.

O cache `Library/com.unity.addressables/aa/Windows` está certo: tem 2523 arquivos, que são os 2525 menos esses 2.

**2. Lixo de teste ao lado do `.exe`, cerca de 320 MB:**
- 15 pastas `conferir_*`;
- 18 `teste_carretel_*.png` e 9 `teste_guarda_roupa_*`;
- `desempenho.txt`, `memoria_*.txt`, `percurso.txt` e `teste_quarto.txt`.

**3. O `empacotar.py` levaria a pasta `PipaVerse_BackUpThisFolder_ButDontShipItWithYourGame`, de 2,3 GB, para o jogador.** O filtro `*_DoNotShip*` não pega "DontShip". Também levaria o lixo do item 2.

| | Tamanho |
|---|---|
| Pasta da b20 inteira | 8,9 GB |
| O que o empacotar listava hoje (já com a correção) | 6,69 GB em 2570 arquivos |
| **Entregável limpo estimado** | **~4,25 GB**, sem os 2 órfãos |

### Distribuição

- **Pasta pública:** `https://downloads.pipa-verso.com`, ligada ao balde R2.
- **Testei hoje:**
  - `canal/estavel.json` dá **404**: nenhuma versão do jogo foi publicada ainda;
  - `launcher/estavel.json` dá 200: a autoatualização do launcher 0.1.0 está no ar.
- **Como o launcher baixa** (`tools/launcher/src-tauri/src/config.rs` e `atualizador.rs`):
  1. lê `<downloads>/canal/estavel.json`;
  2. baixa `versoes/<v>/manifesto.json` e o `.sig`;
  3. confere a assinatura Ed25519 com a chave pública embutida;
  4. baixa `objetos/<aa>/<sha256>[.gz]` com retomada, conferindo o SHA-256.

  Ele abre o `PipaVerse.exe --bilhete=<x>`, e o jogo troca o bilhete em `api.pipa-verso.com`. O jogo já tem `Scripts/Online/*` e `Resources/Online/servidor.json`, que aponta para `https://api.pipa-verso.com`.
- **Chave privada do manifesto:** `tools/online/segredos/manifesto_ed25519.key` **existe**. A pública dos segredos é igual à embutida no launcher (`src-tauri/chaves/manifesto_ed25519.pub`).
- **Credencial do R2:** `tools/online/segredos/beta_credenciais.env` e `servidor_env.txt` têm `R2_CONTA`, `R2_CHAVE_ID`, `R2_CHAVE_SEGREDO`, `R2_BALDE` e `R2_OBJETO_INSTALADOR` preenchidos. Conferi só se existem, sem mostrar valores. Mas a memória de 01/12 diz que esse token é **só leitura**: é o do servidor, para assinar o `download_link`.
  - **Não existe credencial de ESCRITA.**
  - Não existe ferramenta de envio: rclone, wrangler, aws e boto3 não estão instalados.
  - Não há script de envio no repositório. O instalador de 01/12 foi enviado à mão.
  - O painel do Cloudflare não aceita arquivos acima de 300 MB, e a build tem arquivos de ~1,2 GB e ~1,9 GB. Então o envio precisa ser pela API S3.
- **Próxima versão:** **0.1.0**, a primeira do jogo, no canal `estavel`. A `bundleVersion` do ProjectSettings é "1.0". Não mexi: o launcher usa a versão do manifesto.
- **Disco:** D: tem **74 GB livres**; a LEI pede 30 GB ou mais.

  | Uso previsto | Tamanho |
  |---|---|
  | Build nova | ~6,5 a 9 GB |
  | b20 guardada até a nova passar | 8,9 GB |
  | Saída do empacotar | ~4 GB |
  | Instalação de teste do launcher | ~4,3 GB |
  | **Total** | **~25 GB** |

  Sobram cerca de 49 GB: dá.

---

## 1. O que mudou no Unity63 desde a sincronização da b20 (01/12, 11:46)

Simulei só lendo, comparando `PipaVerse-Web/web_origem.json` com o disco do Unity63. Script e resultado em
`C:\Users\USURIO~2\AppData\Local\Temp\claude\9755f735e9a4ba49\0dc3cc47-62cc-461a-a86b-bb97af942136\scratchpad\simula_sinc.txt`.

### Arquivos já registrados na cópia

**163 mudaram**, dos quais 158 não são `.meta`. São 68 `.cs` e mais:
- `ReeloCity.unity` e mais uma cena;
- 22 malhas e materiais de Cenario (calçadas do Centro, malha viária, skate);
- `Resources/escadas_mao.json`, `AvatarProprio/Catalogo.asset` e `NavMeshBairros/LajeNova.asset`;
- 3 `.anim` da pipa;
- 4 grupos Addressables.

### Arquivos que sumiram do original: 780

A sincronização vai apagá-los da cópia: 381 de Cenario, 129 de Resources, 106 de Otimizado, 50 de PipasModelos e 29 `.cs`. Isso vem da limpeza do mapa de 02/12 e dos órfãos apagados.

### Arquivos novos de código, Resources e Addressables: 49

As dependências novas de cena só aparecem depois do `web_medir`.
- **Modo Online inteiro:** `Scripts/Online/*`, `ModoJogo.cs`, `JogoBoasVindas.cs` e `Resources/Online/servidor.json`.
- **Item i14:** `pose_i14_*.json` e `Pipa/i14_carretel.json`.
- **Provocações:** `Manobras/ape_prov_*.png`.
- **Outros:** `andar_natural.anim`, `Vila_Patamares_pedra_exata.asset`, `Correcao*.cs`, `SemRamais.cs`, `JogoQuartoDoJogador.cs`, `InventarioBau.cs` e `InventarioSkateBag.cs`.

`find -newermt` no disco conta **5549** arquivos de Assets (sem `.meta`) modificados desde então. A maioria é reimportação e limpeza. Quem decide o que vai é a `sincronizar.py`, pelo carimbo de tamanho e data.

### `.cs` diferentes entre os dois projetos: 46

Nos 46 a versão do **Unity63 é a mais nova**, de 01/12 17:28 a 02/12 18:52. A da cópia é de 20/10 a 01/12 16:26. Ainda faltam na cópia 20 `.cs` novos (Online e outros).

**Sobre a advertência das PENDENCIAS, seção 1.** A advertência é para não copiar a web POR CIMA do Unity63. A sincronização faz o caminho inverso (Unity63 → web), que é o certo. Conferi os 9 arquivos da lista: `Jogo`, `Jogador`, `Missao`, `Pipa`, `Skate`, `EmpinarComoJogador`, `FiosLod`, `NavegacaoNpc` e `PesNoChao`.
- Só `Jogo.cs` e `EmpinarComoJogador.cs` têm na web membros que o Unity63 não tem: `Toque()`, `Puxada` e `sobe`.
- Eles foram **tirados de propósito** no commit e678f1463 (i14: as 8 animações aprovadas das mãos substituíram o "toque na linha").
- Então a versão da web é a velha e a sincronização deve sobrescrevê-la. Nenhuma correção da web se perde.

### Pacotes

O `Packages/manifest.json` do Unity63 tem pacotes que não estão comitados no git:
- `com.unity.microsoft.gdk` e `.tools`;
- `postprocessing`, `purchasing` e `services.cloud-build`;
- `UnityMeshSimplifier` (git).

A cópia web já tem o mesmo manifest, então a b20 saiu com eles. Não mexi (só o que ele mandou). Fica como observação.

### Itens de hoje (01 e 02)

- **Item 01:** o agente está mexendo em `WebMalhasLegiveis.cs` e `WebSetoresCenas.cs`, que estão travados em `tools/pedidos_2026-12-03/travas/`. A `codigo_pipeline` da sincronização (`python -c "import sincronizar; sincronizar.codigo_pipeline(True)"`) hoje acusa **`DIVERGE: WebMalhasLegiveis.cs (a cópia é mais nova que tools/web)`**.
  - **A sincronização FALHA de propósito enquanto o item 01 não levar a versão final para `tools/web/`.**
  - É o código versionado. A cópia em `PipaVerse-Web/Assets/WebOtimizar/Editor` tem de ser igual a ele.
- **Item 02:** os JSON da escada (`pose_escada_mao_*.json`, incluindo o novo `pose_escada_mao_deslizar.json`) entram sozinhos pela regra "tudo de Resources" da `sincronizar.py`.

### Correções fixadas (`conferir_correcoes.py`, LEI 02/12)

Hoje: **89 OK e 11 falhas**. São as 11 malhas `Torre_T*_Corpo_elev.001.asset` do I11, que "não estão na cópia" porque `dependencias.txt` ainda é a da b20. Elas entram depois do `web_medir` e da sincronização. Se continuarem falhando depois disso, **parar**.

---

## 2. O que deixei pronto

| Arquivo | O que é |
|---|---|
| `03_build_limpa/rodar_build_limpa.sh` | Roteiro inteiro, na ordem: trava do Unity → `web_medir` (para se der N=0) → `unir_dependencias` → fecha o editor (só se estiver limpo; **nunca mata Unity**) → `limpar_ps_b19.py` → `build_limpa.sh`. |
| `03_build_limpa/build_limpa.sh` | É o `build20.sh` com estas diferenças: exige `LIBERADO`; trava `.trava_unity_web` com `mkdir` checado; **tira a `Build/Windows` antiga do lugar** (vira `Build/Windows_b20_antes_limpa`) para o Unity gravar numa pasta vazia; depois da build reprova se houver **bundle fora do catálogo** ou **lixo de teste** ao lado do `.exe`; exige a linha `GENIES_PACOTE=False`; e mantém as conferências da b20 (bloco 115, disco, setores de hoje, colisor fantasma). |
| `03_build_limpa/subir_r2.py` | Envio ao R2 pela API S3 (boto3). Envia os objetos que faltam, depois o manifesto, e o **canal por último**: o launcher nunca vê uma versão pela metade. Modos: `simular`, `subir` e `conferir`. O `conferir` testa a assinatura e o tamanho de cada objeto pelo domínio público. |
| `tools/distribuicao/empacotar.py` (2 correções) | **(a)** `EXCLUIR` agora pega `*DontShip*`, `conferir*`, `teste_*`, `desempenho*.txt`, `memoria_*.txt` e `percurso*.txt`. **(b)** `sys.stdout.reconfigure(utf-8)`: o "→" do relatório **derrubava o empacotamento** no console do Windows (cp1252) logo no 1º arquivo comprimido. Testei com uma build falsa no scratchpad: a pasta BackUp, `conferir_x` e `desempenho.txt` ficaram de fora, e a assinatura bateu. Cópia de antes em `antes/empacotar_2026-12-03.py`. |

**O que "limpa" quer dizer aqui:**
- pasta de saída vazia;
- setores refeitos com a cidade de hoje (`WebOtimizar.Windows`, LEI 26/11);
- lista de arquivos refeita com o editor aberto;
- nenhum arquivo de build antiga nem de teste no pacote.

**O que NÃO apagar:**
- `Library/` inteira e `Library/Bee` da cópia: do zero, a compilação passa de 108 min para muito mais, e o cache de Addressables já está certo;
- `AddressableAssetsData/AssetGroups`: a `WebSetoresCenas.Dividir` refaz os grupos.

**Sobre o "sync completo de 80 min":**
- Desde a LEI de 26/11, toda build usa a `sincronizar.py` (incremental: só copia o que mudou de tamanho ou data), com as ProjectSettings da cópia guardadas e devolvidas, mais o `WebOtimizar.Windows` completo.
- Foi assim nas b17 a b20. A cópia "só dos arquivos mudados" à mão (build2..6) ficou proibida, porque deixava setores velhos.
- O tempo longo é o do `WebOtimizar.Windows`, que refaz os setores: cerca de 3 h na b20. Ele é obrigatório.

---

## 3. Passo a passo na hora (depois de LIBERADO)

Todos os comandos são rodados a partir de `D:/Pipa Verse/Pipa-Verse` (Git Bash).

### Passo 1: conferir que pode compilar

LEI `feedback-nunca-compilar-com-pendencia`. Conferir:
1. Itens 01 e 02 do lote 03/12 aplicados e aprovados (incluindo o deslizar da escada).
2. `git status`: o coordenador já comitou.
3. `python -c "import sys; sys.path.insert(0,'tools/web'); import sincronizar; sincronizar.codigo_pipeline(True)"` tem de dizer **`IGUAL ao versionado`**. Se disser `DIVERGE`, o item 01 ainda não levou o `.cs` para `tools/web`.
4. RAM livre de 5 GB ou mais; `tools/.PARAR_MEMORIA` ausente; nenhum outro agente com a trava do Unity; `PipaVerse.exe` fechado.
5. Avisar as outras sessões que a máquina vai ficar cerca de 3 h compilando.

Depois: `touch tools/pedidos_2026-12-03/03_build_limpa/LIBERADO` (só o coordenador).

### Passo 2: editor do Unity63 aberto, fora do Play

Se o editor estiver fechado:
```
"/c/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe" -projectPath "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63" &
bash tools/rs.sh so_play.cs 30        # esperar play=False compilando=False
```

### Passo 3: rodar desanexado, com vigia

LEI `feedback-acompanhar-build`.
```
nohup bash tools/pedidos_2026-12-03/03_build_limpa/rodar_build_limpa.sh >> tools/pedidos_2026-12-03/03_build_limpa/build.log 2>&1 &
```
O vigia é um Monitor com um laço até `grep -q "TUDO FIM" tools/pedidos_2026-12-03/03_build_limpa/build.log`. No fim:
- ler o `build.log`;
- conferir **Succeeded**, `erros CS: 0`, `GENIES_PACOTE=False`, `SETORES DE HOJE: OK`, colisor fantasma OK, e `bundles … fora do catálogo: 0; lixo de teste … 0`;
- avisar o Eduardo na hora, com PushNotification.

Se falhar: corrigir, relançar e contar a ele.

Tempo estimado: `web_medir` ~14 min, sincronização ~5 min, compilação ~3 h.

### Passo 4: medir antes de empacotar

LEI `feedback-otimizar-antes-de-compilar`. Só com a ordem do Eduardo, porque o lote proíbe Play de agente.
1. Copiar o save: `cp -rp "/c/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse" tools/pedidos_2026-12-03/03_build_limpa/save_antes_medir`.
2. Medir: `"D:/Pipa Verse/PipaVerse-Web/Build/Windows/PipaVerse.exe" -medir` e depois `-medir -pc-fraco`. O resultado sai em `desempenho.txt`, ao lado do `.exe`.
3. Mostrar os números a ele. Alvo: PC fraco 45 fps ou mais, Alta 30 ou mais.
4. Devolver o save (LEI `feedback-teste-nao-apaga-save`).

Os arquivos de medição ficam fora do pacote pelo novo `EXCLUIR`.

### Passo 5: empacotar a versão 0.1.0

Fora do repositório, em D: (cerca de 4 GB, 15 a 25 min de gzip):
```
python tools/distribuicao/empacotar.py build --entrada "D:/Pipa Verse/PipaVerse-Web/Build/Windows" --saida "D:/Pipa Verse/PipaVerso_downloads" --versao 0.1.0 --comprimir
python tools/distribuicao/empacotar.py conferir --saida "D:/Pipa Verse/PipaVerso_downloads"          # "Assinatura OK … 0 com problema"
python tools/pedidos_2026-12-03/03_build_limpa/subir_r2.py simular --saida "D:/Pipa Verse/PipaVerso_downloads"
```
Conferir que o manifesto **não** tem `BackUpThisFolder`, `conferir`, `teste_` nem `desempenho`, e que o total fica perto de 4 a 4,5 GB.

### Passo 6: teste do launcher com downloads LOCAIS, antes de subir de verdade

Terminal 1:
```
python tools/launcher/teste/servidor_downloads.py --pasta "D:/Pipa Verse/PipaVerso_downloads" --porta 8791
```

Terminal 2. Usa o launcher de release, com o servidor real e uma pasta de dados de teste, para não mexer na sessão do Eduardo:
```
PV_LAUNCHER_DOWNLOADS=http://127.0.0.1:8791 PV_LAUNCHER_DADOS="D:/Pipa Verse/teste_launcher_dados" \
  tools/launcher/src-tauri/target/release/PipaVerso.exe
```
No launcher:
1. Entrar com a conta de teste (`tools/online/segredos/launcher_teste_conta.json`).
2. Escolher a pasta de instalação `D:/Pipa Verse/teste_instalacao`.
3. Instalar e esperar a barra chegar ao fim.
4. Clicar em **Jogar**. O jogo tem de abrir e entrar no Modo Online pelo bilhete.
5. Fechar, e testar "reparar" e "pausar/retomar".

O rodapé mostra "modo de teste".

### Passo 7: credencial de escrita do R2 (falta hoje, só ele ou o painel)

No painel do Cloudflare: R2 → Manage API Tokens → Create → **Object Read & Write**, só no balde de downloads. Gravar os valores em `tools/online/segredos/r2_escrita.env`, que nunca vai ao chat nem ao Git, com as chaves `R2_CONTA`, `R2_BALDE`, `R2_ESCRITA_ID` e `R2_ESCRITA_SEGREDO`.

Depois instalar o boto3 (grátis): `pip install boto3`.

### Passo 8: subir

Só depois do teste do passo 6 aprovado:
```
python tools/pedidos_2026-12-03/03_build_limpa/subir_r2.py subir --saida "D:/Pipa Verse/PipaVerso_downloads"
python tools/pedidos_2026-12-03/03_build_limpa/subir_r2.py conferir     # pelo domínio público: assinatura OK, 0 com problema
curl -s https://downloads.pipa-verso.com/canal/estavel.json          # {"versao": "0.1.0", ...}
```
Opcional, se ele quiser forçar a versão mínima: `bash tools/online/servidor/deploy/beta.sh versao 0.1.0`.

### Passo 9: teste final pelo launcher de verdade

Sem as variáveis `PV_LAUNCHER_DOWNLOADS`/`SERVIDOR`, só com `PV_LAUNCHER_DADOS` de teste. Instalar numa pasta nova, conferir os hashes (o launcher faz isso) e clicar em Jogar.

Depois apagar `D:/Pipa Verse/teste_instalacao` e `teste_launcher_dados` (caminho fixo, sem curinga).

### Passo 10: fechar

- Apagar `Build/Windows_b20_antes_limpa` (8,9 GB). Backup grande só se apaga perguntando a ele (LEI `feedback-substituido-apagado`).
- Commit do coordenador com a lista do RELATORIO.
- Sem push.

---

## 4. Riscos

1. **Itens 01 e 02 não prontos.** Sem eles não se compila (LEI). Com o 02 dependendo da aprovação dele no Blender, é o caminho crítico.
2. **Sincronização bloqueada** por `WebMalhasLegiveis.cs` divergente, enquanto o item 01 não leva o código para `tools/web`. É proposital.
3. **Credencial de escrita do R2 inexistente.** Sem ela não se sobe. O token atual é só leitura.
4. **Unity cai durante a compilação.** Na b20 caiu uma vez no GC do Mono reimportando texturas, e outra quando a sessão fechou. Por isso: rodar com `nohup` e o vigia, e relançar se cair.
5. **Correções fixadas com falha** depois da sincronização: parar, não compilar.
6. **Primeira compilação com o Modo Online e 780 arquivos apagados.**
   - O passo 6 (launcher local + Jogar com bilhete) é a prova de que o online entra.
   - Conferir NPCs, golpes e pixação no `.exe` antes de entregar (memória `pipa-verse-web-build`).
7. **Pacotes novos no manifest** (GDK, purchasing, cloud-build, mesh simplifier), sem commit. Já estavam na b20. Não é bloqueio, mas fica avisado.
8. **Tamanho do envio:** cerca de 4 GB no 1º envio. Nas versões seguintes, só os objetos que mudaram sobem (os nomes são o SHA-256).
