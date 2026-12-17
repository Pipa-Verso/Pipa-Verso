#!/bin/bash
# t29.sh "<ARG>" -> roda ue/rs/cen29_play.cs no Play
cd "D:/Pipa Verse/Pipa-Verse/tools"
sed "s#@ARG@#$1#" ue/rs/cen29_play.cs > ue/rs/cen29_play_tmp.cs
timeout 100 bash rs.sh cen29_play_tmp.cs 80 2>&1 | grep -o '"result":"[^"]*"\|error[^"]*' | head -3
