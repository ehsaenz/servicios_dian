$ErrorActionPreference = 'Stop'
Import-Module WebAdministration
$nombre = 'DIAN.Linux'; $puerto = 47125; $ruta = 'C:\inetpub\dian-linux'
# Nombre publico en el 443 (SNI, con el certificado comodin). Vacio = no crear ese enlace.
$dominio = 'dian.sistemas360.com'
$appid = '{4dc3e181-e14b-4a21-b022-59fc669b0914}'
$ref = Get-Website -Name 'QuantyERP.Linux.API'
$pool = $ref.applicationPool
$hash = (Get-WebBinding -Name 'QuantyERP.Linux.API' -Protocol https | Select-Object -First 1).certificateHash
$store = (Get-WebBinding -Name 'QuantyERP.Linux.API' -Protocol https | Select-Object -First 1).certificateStoreName
"pool de referencia: $pool ; certificado: " + $hash.Substring(0,8) + "... en $store"
if (-not $hash) { throw 'No encuentro el certificado del sitio de referencia.' }
New-Item -ItemType Directory -Path $ruta -Force | Out-Null
@'
<?xml version="1.0" encoding="UTF-8"?>
<configuration>
  <system.webServer>
    <rewrite>
      <rules>
        <rule name="ProxyDianVm" stopProcessing="true">
          <match url="(.*)" />
          <serverVariables>
            <set name="HTTP_X_FORWARDED_HOST" value="{HTTP_HOST}" />
            <set name="HTTP_X_FORWARDED_PROTO" value="https" />
          </serverVariables>
          <action type="Rewrite" url="http://172.31.50.10:8090/{R:1}" />
        </rule>
      </rules>
    </rewrite>
    <security>
      <requestFiltering>
        <requestLimits maxAllowedContentLength="5242880" />
      </requestFiltering>
    </security>
  </system.webServer>
</configuration>
'@ | Set-Content -Path "$ruta\web.config" -Encoding UTF8
if (Get-Website -Name $nombre -ErrorAction SilentlyContinue) { "El sitio $nombre ya existe." } else {
  New-Website -Name $nombre -PhysicalPath $ruta -ApplicationPool $pool -Port $puerto -Ssl | Out-Null
  $b = Get-WebBinding -Name $nombre -Protocol https
  $b.AddSslCertificate($hash, $store)
  "Sitio $nombre creado en el puerto $puerto."
}
# Enlace 443 con nombre (SNI): la entrada publica sin puerto. Convive con el 47125.
if ($dominio) {
  if (Get-WebBinding -Name $nombre -Protocol https -Port 443 -HostHeader $dominio -ErrorAction SilentlyContinue) {
    "El enlace 443 de $dominio ya existe."
  } else {
    New-WebBinding -Name $nombre -Protocol https -Port 443 -HostHeader $dominio -SslFlags 1
    netsh http add sslcert "hostnameport=$dominio:443" "certhash=$hash" "appid=$appid" "certstorename=$store"
    "Enlace 443 de $dominio creado."
  }
}
if (-not (Get-NetFirewallRule -DisplayName 'DIAN IIS 47125' -ErrorAction SilentlyContinue)) {
  New-NetFirewallRule -DisplayName 'DIAN IIS 47125' -Direction Inbound -Protocol TCP -LocalPort $puerto -Action Allow | Out-Null
  "Regla de Windows Firewall creada para $puerto."
}
(Get-Website -Name $nombre).State
