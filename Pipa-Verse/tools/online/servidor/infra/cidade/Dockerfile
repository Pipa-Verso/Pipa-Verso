# Servidor da cidade: o build "Dedicated Server" Linux do Pipa Verse (Unity + FishNet), sem gráfico.
# O build entra em ./build (deploy/enviar_cidade.sh) com o executável PipaVerseServidor.x86_64.
# Ainda não existe: depende do módulo Linux do Unity (tutorial, passo 5) e da fase 2 do plano.
FROM ubuntu:24.04
RUN apt-get update -q && apt-get install -y -q --no-install-recommends ca-certificates libglib2.0-0 && rm -rf /var/lib/apt/lists/* \
    && useradd -m -u 10001 cidade
COPY --chown=cidade:cidade build/ /cidade/
USER cidade
WORKDIR /cidade
EXPOSE 7770/udp
# Os dados de conexão (Nakama, segredo, faixa) vêm das variáveis de ambiente do docker-compose.
ENTRYPOINT ["./PipaVerseServidor.x86_64", "-batchmode", "-nographics", "-logFile", "-"]
