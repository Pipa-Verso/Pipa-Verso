# Variante Android experimental

Use Python 3.12+ na raiz. A preparação lê o projeto principal, inclusive mudanças locais e pacotes embutidos, e cria uma cópia física sem Library nem Gerado. Reserve espaço para a cópia, a importação inicial, o APK e os bundles. O gerador de cidade exige mais 30 GB livres. Escolha um caminho curto fora do repositório.

```powershell
python -B tools/android/conteudo.py preparar C:\pv7 leve --curto
python -B -m unittest discover -s tools/android -v
```

Com `--curto`, a cópia fica em `DESTINO/PVAndroid` e o pacote em `DESTINO/pacote`. Use uma pasta nova e curta para evitar o limite de caminhos do Windows. A revisão e o perfil permanecem no manifesto. Sem a opção, vale a estrutura longa descrita abaixo.

O primeiro comando imprime os argumentos para uma execução futura do editor registrado em ProjectVersion.txt com suporte Android. A ferramenta não inicia o editor. Use os argumentos impressos apenas na cópia. A entrada é `PipaVerse.EditorTools.ConteudoAndroid.Build`. Mantenha dispositivo gráfico disponível para a calibração do atlas. Cada rodada exige uma pasta nova. Em falha, preserve o log e descarte a rodada da comparação.

Na cópia, as miniaturas são separadas dos dois catálogos. A criação e a Bag pedem as imagens visíveis de forma assíncrona e liberam cada imagem ao sair a última célula que a usa. O avatar mantém a peça vestida separada da miniatura. A cada quatro trocas com renovação da grade, a criação verifica peças sem usuário. Conferir rolagem, retorno à aba, compra, cancelamento, roupas de ambos os corpos e retorno ao quarto no aparelho.

| Perfil de build | Albedos selecionados | Triângulos alvo médio / longe |
|---|---|---|
| leve | até 512 px, ASTC 8×8 | 55% / 45% |
| equilibrado | até 1024 px, ASTC 6×6 | 80% / 70% |

O atlas distante conserva a resolução requerida pelo shader com o ASTC do perfil. A redução só troca referências visuais de MeshRenderer nos anéis médio e longe. Mantém o original quando faltam leitura ou condições de simplificação. O gerador existente divide a cidade inteira para manter a cobertura. O primeiro ensaio deve ficar restrito a quarto, Vila, Praça e voo entre setores. A variante é escolhida no empacotamento. Configurações de qualidade em execução continuam sob controle do jogo.

Abertura e Quarto entram no player. ReeloCity, os três anéis e os grupos compartilhados usam o catálogo local. A saída fica em `DESTINO/Android/REVISAO/PERFIL/pacote`. Confira a unidade antes de usar e registre o SHA-256 impresso junto ao ensaio.

```powershell
python -B tools/android/conteudo.py verificar "C:\pv7\pacote"
```

- `entradas.json` registra o estado Git e hashes dos arquivos copiados. `android.json` vincula a rodada à fonte, à revisão e ao perfil.
- `manifesto.json` relaciona cenas, células, caixas, dependências, derivados e saídas. Bytes estimados somam arquivos de origem por cena e repetem dependências compartilhadas. Use `layout.json` para investigar duplicação e tamanho empacotado.
- `inventario.jsonl` registra GlobalObjectId por renderizador na fonte e nas cenas geradas. Esses IDs são locais à cena e podem mudar na divisão. Os arquivos de interações permitem conferir lugares e marcos por nome e posição. Os testes de saves, missões, portas, colisões e rede ainda exigem execução.
- O verificador compara hashes e confere catálogo e bundles dentro do APK. A verificação não autentica a assinatura nem mede memória residente. Preserve o pacote inteiro por rodada. Não promova o piloto sem validar os critérios de memória e paridade de docs/architecture/android-conteudo.md.
