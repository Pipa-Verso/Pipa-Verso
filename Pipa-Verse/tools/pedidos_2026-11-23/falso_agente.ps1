param([int]$MB=300)
$b = New-Object byte[] ($MB*1MB); for($i=0;$i -lt $b.Length;$i+=4096){$b[$i]=1}; Start-Sleep 300
