# Ejecutar como administrador. Pone en la web publicada (C:\inetpub\eureka_web) la IP actual del Wi-Fi como
# servidor SOAP, para que los clientes vean "Servidor activo · <IP>:8087". Volver a ejecutarlo si cambia la IP.
$ip = (Get-NetIPAddress -InterfaceAlias 'Wi-Fi' -AddressFamily IPv4).IPAddress
$f = 'C:\inetpub\eureka_web\appsettings.json'
$t = [IO.File]::ReadAllText($f) -replace '"Host":\s*"[^"]*"', ('"Host": "' + $ip + '"')
[IO.File]::WriteAllText($f, $t, (New-Object Text.UTF8Encoding $false))
& "$env:windir\system32\inetsrv\appcmd.exe" recycle apppool /apppool.name:EUREKA_WEB
Select-String $f -Pattern '"Host"' | ForEach-Object Line
