#!/bin/bash
# 23/11/2026 (T23, REGRAS 23/11 00:10): só AVISA quando T23 é o 1º de tools/.fila_unity.txt e a tools/.trava_unity está livre.
# NÃO pega a trava: quem pega é o agente, à mão.
T="D:/Pipa Verse/Pipa-Verse/tools"
until [ "$(head -1 "$T/.fila_unity.txt" 2>/dev/null | tr -d '\r ')" = "T23" ] && [ ! -d "$T/.trava_unity" ]; do sleep 30; done
echo "$(date +%T) AVISO: T23 é o 1º da fila e a trava do Unity está livre"
