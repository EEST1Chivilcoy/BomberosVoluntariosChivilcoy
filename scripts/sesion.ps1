<#
.SYNOPSIS
Entorno de desarrollo por sesión: cada worktree levanta la app en su puerto y contra su propia
copia de la base de trabajo.

.DESCRIPTION
La base de trabajo es `bomberos2`, en el MySQL o MariaDB local. Cada sesión usa una copia,
`bomberos2_<nombre>`. El servidor, el usuario y la contraseña salen del user-secret
`ConnectionString` de FireForce.Core, que comparten todos los worktrees; el script solo cambia la
base y nunca muestra la contraseña.

Comandos:
  crear <nombre>                 Copia bomberos2 en bomberos2_<nombre>.
  levantar <nombre> -Puerto <n>  Levanta la app de este worktree en http://localhost:<n> contra
                                 bomberos2_<nombre>. Queda en primer plano hasta que se detiene.
                                 En el navegador se entra por http://<nombre>.localhost:<n>, para
                                 que la sesión de una instancia no pise la de otra.
  sql <nombre> "<consulta>"      Ejecuta una consulta contra bomberos2_<nombre> y muestra el resultado.
                                 Sirve para comprobar lo que guardó la app o armar un escenario.
  pendientes <nombre>            Corre `dotnet ef migrations has-pending-model-changes` contra
                                 bomberos2_<nombre>.
  borrar <nombre>                Borra bomberos2_<nombre>.
  listar                         Muestra las bases bomberos2 y sus copias.
  restaurar -Archivo <dump.sql>  Crea bomberos2 desde un dump de mysqldump. Con -Reemplazar,
                                 borra antes la bomberos2 existente.

.EXAMPLE
.\scripts\sesion.ps1 crear partes
.\scripts\sesion.ps1 levantar partes -Puerto 5201
.\scripts\sesion.ps1 borrar partes
#>
param(
    [Parameter(Mandatory = $true, Position = 0)]
    [ValidateSet('crear', 'levantar', 'pendientes', 'sql', 'borrar', 'listar', 'restaurar')]
    [string]$Comando,

    [Parameter(Position = 1)]
    [string]$Nombre,

    [Parameter(Position = 2)]
    [string]$Consulta,

    [int]$Puerto,

    [string]$Archivo,

    [switch]$Reemplazar
)

$ErrorActionPreference = 'Stop'
$BaseDeTrabajo = 'bomberos2'
$Raiz = Split-Path -Parent $PSScriptRoot
$ProyectoHost = Join-Path $Raiz 'FireForce.Core'

function Get-CadenaDeConexion {
    $linea = dotnet user-secrets list --project $ProyectoHost | Where-Object { $_ -like 'ConnectionString = *' }
    if (-not $linea) { throw 'No hay un user-secret ConnectionString en FireForce.Core.' }
    return $linea.Substring('ConnectionString = '.Length)
}

# Separa la cadena en claves y valores. Un valor entre comillas que contiene ';' no se admite.
function Get-PartesDeCadena([string]$Cadena) {
    $partes = @{}
    foreach ($p in $Cadena.Split(';')) {
        if ($p -match '^\s*([^=]+?)\s*=\s*(.*?)\s*$') {
            $valor = $Matches[2]
            if ($valor.Length -ge 2 -and ($valor[0] -eq '"' -or $valor[0] -eq "'") -and $valor[-1] -eq $valor[0]) {
                $valor = $valor.Substring(1, $valor.Length - 2)
            }
            $partes[$Matches[1].ToLowerInvariant()] = $valor
        }
    }
    $buscar = { param($claves) foreach ($c in $claves) { if ($partes.ContainsKey($c)) { return $partes[$c] } } }
    return @{
        Servidor = & $buscar @('server', 'host', 'data source', 'datasource')
        Puerto   = & $buscar @('port')
        Usuario  = & $buscar @('user', 'user id', 'userid', 'uid', 'username')
        Clave    = & $buscar @('password', 'pwd')
    }
}

function Set-BaseEnCadena([string]$Cadena, [string]$Base) {
    $patron = '(?i)(^|;)\s*(database|initial catalog)\s*=[^;]*'
    if ($Cadena -match $patron) { return [regex]::Replace($Cadena, $patron, "`$1Database=$Base") }
    return $Cadena.TrimEnd(';') + ";Database=$Base"
}

# Ejecuta la acción con esas variables de entorno y deja las anteriores al terminar, aunque falle:
# la cadena de conexión tiene la contraseña y no tiene que quedar en la terminal de quien llama.
function Invoke-ConEntorno([hashtable]$Variables, [scriptblock]$Accion) {
    $anteriores = @{}
    foreach ($nombre in $Variables.Keys) {
        $anteriores[$nombre] = [Environment]::GetEnvironmentVariable($nombre, 'Process')
        [Environment]::SetEnvironmentVariable($nombre, $Variables[$nombre], 'Process')
    }
    # En PowerShell 5.1, si quien llama redirige la salida de errores, cada advertencia que un
    # programa escribe ahí (dotnet, mysqldump) cortaría el script. Los fallos se miden por el
    # código de salida.
    $ErrorActionPreference = 'Continue'
    try { & $Accion }
    finally {
        foreach ($nombre in $anteriores.Keys) { [Environment]::SetEnvironmentVariable($nombre, $anteriores[$nombre], 'Process') }
    }
}

function Get-Herramienta([string[]]$Nombres) {
    foreach ($n in $Nombres) {
        $cmd = Get-Command $n -ErrorAction SilentlyContinue
        if ($cmd) { return $cmd.Source }
    }
    $carpetas = @(Get-ChildItem 'C:\Program Files\MariaDB*\bin', 'C:\Program Files\MySQL\*\bin' -Directory -ErrorAction SilentlyContinue)
    foreach ($carpeta in $carpetas) {
        foreach ($n in $Nombres) {
            $ruta = Join-Path $carpeta.FullName "$n.exe"
            if (Test-Path $ruta) { return $ruta }
        }
    }
    throw "No se encontró ninguno de estos programas: $($Nombres -join ', ')."
}

function Get-ArgumentosDeConexion($Partes) {
    $argumentos = @('-h', $Partes.Servidor, '-u', $Partes.Usuario)
    if ($Partes.Puerto) { $argumentos += @('-P', $Partes.Puerto) }
    return $argumentos
}

function Invoke-Sql([string]$Sql, [string]$Base) {
    $partes = Get-PartesDeCadena (Get-CadenaDeConexion)
    $mysql = Get-Herramienta @('mariadb', 'mysql')
    $argumentos = (Get-ArgumentosDeConexion $partes) + @('--default-character-set=utf8mb4', '-N', '-B')
    if ($Base) { $argumentos += $Base }
    Invoke-ConEntorno @{ MYSQL_PWD = $partes.Clave } {
        $salida = & $mysql @argumentos -e $Sql
        if ($LASTEXITCODE -ne 0) { throw "Falló la consulta (código $LASTEXITCODE)." }
        $salida
    }
}

function Test-Base([string]$Base) {
    $existe = Invoke-Sql "SELECT COUNT(*) FROM information_schema.schemata WHERE schema_name = '$Base';"
    return ([int]$existe) -gt 0
}

function Get-BaseDeSesion([string]$NombreDeSesion) {
    if (-not $NombreDeSesion) { throw 'Falta el nombre de la sesión.' }
    # Sin mayúsculas ni guion bajo: el nombre también es un subdominio de localhost.
    if ($NombreDeSesion -cnotmatch '^[a-z0-9]{1,40}\z') {
        throw 'El nombre de la sesión lleva solo minúsculas y números (por ejemplo, partes).'
    }
    return "${BaseDeTrabajo}_$NombreDeSesion"
}

function Get-ArchivoTemporal([string]$Prefijo) {
    # Los volcados tienen datos personales: van a la carpeta temporal del usuario y se borran al
    # terminar. Si el proceso se corta de golpe, quedan como sesion-*.sql en esa carpeta.
    return Join-Path ([IO.Path]::GetTempPath()) "sesion-$Prefijo-$PID-$([Guid]::NewGuid().ToString('N')).sql"
}

# Crea la base e importa el volcado. Si algo falla, borra la base a medio cargar.
function New-BaseDesdeVolcado([string]$Ruta, [string]$Base) {
    Invoke-Sql "CREATE DATABASE ``$Base`` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;"
    try {
        Invoke-Sql "SET NAMES utf8mb4; source $($Ruta.Replace('\', '/'));" $Base | Out-Null
    }
    catch {
        Invoke-Sql "DROP DATABASE IF EXISTS ``$Base``;" | Out-Null
        throw
    }
}

switch ($Comando) {
    'listar' {
        Invoke-Sql "SELECT schema_name FROM information_schema.schemata WHERE schema_name = '$BaseDeTrabajo' OR schema_name LIKE '${BaseDeTrabajo}\_%' ORDER BY schema_name;"
    }

    'crear' {
        $base = Get-BaseDeSesion $Nombre
        if (-not (Test-Base $BaseDeTrabajo)) { throw "No existe la base de trabajo $BaseDeTrabajo. Creala con: sesion.ps1 restaurar -Archivo <dump.sql>" }
        $existe = Test-Base $base
        if ($existe -and -not $Reemplazar) { throw "Ya existe $base. Para empezar de nuevo, agregá -Reemplazar." }

        $partes = Get-PartesDeCadena (Get-CadenaDeConexion)
        $dump = Get-Herramienta @('mariadb-dump', 'mysqldump')
        $temporal = Get-ArchivoTemporal "copia-$base"
        Write-Host "Copiando $BaseDeTrabajo en $base..."
        try {
            # Primero el volcado: si falla, la copia anterior sigue intacta.
            $argumentos = (Get-ArgumentosDeConexion $partes) + @('--single-transaction', '--routines', '--triggers', '--hex-blob', '--default-character-set=utf8mb4', "--result-file=$temporal", $BaseDeTrabajo)
            Invoke-ConEntorno @{ MYSQL_PWD = $partes.Clave } {
                & $dump @argumentos
                if ($LASTEXITCODE -ne 0) { throw "Falló el volcado de $BaseDeTrabajo (código $LASTEXITCODE)." }
            }
            if ($existe) { Invoke-Sql "DROP DATABASE ``$base``;" }
            New-BaseDesdeVolcado $temporal $base
        }
        finally { Remove-Item $temporal -ErrorAction SilentlyContinue }
        Write-Host "Lista: $base"
    }

    'borrar' {
        $base = Get-BaseDeSesion $Nombre
        if (-not (Test-Base $base)) { Write-Host "No existe $base."; break }
        Invoke-Sql "DROP DATABASE ``$base``;"
        Write-Host "Borrada: $base"
    }

    'restaurar' {
        if (-not $Archivo -or -not (Test-Path $Archivo -PathType Leaf)) { throw 'Indicá el archivo del dump con -Archivo <ruta>.' }
        $existe = Test-Base $BaseDeTrabajo
        if ($existe -and -not $Reemplazar) { throw "Ya existe $BaseDeTrabajo. Para reemplazarla, agregá -Reemplazar." }

        $temporal = Get-ArchivoTemporal "restaurar-$BaseDeTrabajo"
        try {
            # Los dumps de producción usan utf8mb4_0900_ai_ci, que MariaDB 10.11 no conoce. Se
            # lee y se escribe en Latin-1, que conserva cada byte tal cual: los binarios de las
            # imágenes pueden venir crudos y otra codificación los corrompe.
            $bytes = [Text.Encoding]::GetEncoding(28591)
            $texto = [IO.File]::ReadAllText((Resolve-Path $Archivo).Path, $bytes)
            [IO.File]::WriteAllText($temporal, $texto.Replace('utf8mb4_0900_ai_ci', 'utf8mb4_unicode_ci'), $bytes)
            $texto = $null
            if ($existe) { Invoke-Sql "DROP DATABASE ``$BaseDeTrabajo``;" }
            Write-Host "Restaurando $Archivo en $BaseDeTrabajo..."
            New-BaseDesdeVolcado $temporal $BaseDeTrabajo
        }
        finally { Remove-Item $temporal -ErrorAction SilentlyContinue }
        Write-Host "Lista: $BaseDeTrabajo. La app le aplica las migraciones pendientes al arrancar."
    }

    'levantar' {
        $base = Get-BaseDeSesion $Nombre
        if (-not $Puerto) { throw 'Indicá el puerto con -Puerto <n>.' }
        if (-not (Test-Base $base)) { throw "No existe $base. Creala con: sesion.ps1 crear $Nombre" }
        $ocupado = Get-NetTCPConnection -State Listen -LocalPort $Puerto -ErrorAction SilentlyContinue
        if ($ocupado) { throw "El puerto $Puerto ya está en uso (proceso $($ocupado[0].OwningProcess)). Elegí otro; no detengas un servidor que no levantaste vos." }

        $entorno = @{
            ConnectionString       = Set-BaseEnCadena (Get-CadenaDeConexion) $base
            ASPNETCORE_ENVIRONMENT = 'Development'
            ASPNETCORE_URLS        = "http://localhost:$Puerto"
        }
        Write-Host "Levantando $Raiz contra $base en http://$Nombre.localhost:$Puerto"
        Invoke-ConEntorno $entorno { dotnet run --project $ProyectoHost --no-launch-profile }
    }

    'sql' {
        $base = Get-BaseDeSesion $Nombre
        if ([string]::IsNullOrWhiteSpace($Consulta)) { throw 'Indicá la consulta, entre comillas.' }
        if (-not (Test-Base $base)) { throw "No existe $base. Creala con: sesion.ps1 crear $Nombre" }
        $partes = Get-PartesDeCadena (Get-CadenaDeConexion)
        $mysql = Get-Herramienta @('mariadb', 'mysql')
        # La consulta va por la entrada estándar, en UTF-8: como argumento, PowerShell 5.1 le quita
        # las comillas dobles; leída de un archivo con "source", un error no cambia el código de
        # salida y la consulta parece haber andado.
        $proceso = [Diagnostics.ProcessStartInfo]::new($mysql)
        $proceso.Arguments = ((Get-ArgumentosDeConexion $partes) + @('--default-character-set=utf8mb4', '--table', $base) |
            ForEach-Object { '"' + $_.Replace('"', '\"') + '"' }) -join ' '
        $proceso.UseShellExecute = $false
        $proceso.RedirectStandardInput = $true
        $proceso.RedirectStandardOutput = $true
        $proceso.RedirectStandardError = $true
        $proceso.StandardOutputEncoding = [Text.UTF8Encoding]::new($false)
        $proceso.StandardErrorEncoding = [Text.UTF8Encoding]::new($false)
        $proceso.EnvironmentVariables['MYSQL_PWD'] = $partes.Clave
        $ejecucion = [Diagnostics.Process]::Start($proceso)
        $salida = $ejecucion.StandardOutput.ReadToEndAsync()
        $errores = $ejecucion.StandardError.ReadToEndAsync()
        $bytes = [Text.UTF8Encoding]::new($false).GetBytes($Consulta + "`n")
        $ejecucion.StandardInput.BaseStream.Write($bytes, 0, $bytes.Length)
        $ejecucion.StandardInput.Close()
        $ejecucion.WaitForExit()
        if ($salida.Result) { $salida.Result.TrimEnd() }
        if ($ejecucion.ExitCode -ne 0) { throw "Falló la consulta (código $($ejecucion.ExitCode)): $($errores.Result.Trim())" }
    }

    'pendientes' {
        $base = Get-BaseDeSesion $Nombre
        if (-not (Test-Base $base)) { throw "No existe $base. Creala con: sesion.ps1 crear $Nombre" }
        $entorno = @{
            ConnectionString       = Set-BaseEnCadena (Get-CadenaDeConexion) $base
            ASPNETCORE_ENVIRONMENT = 'Development'
        }
        Push-Location $Raiz
        try {
            Invoke-ConEntorno $entorno {
                dotnet ef migrations has-pending-model-changes --project FireForce.Data --startup-project FireForce.Core
                if ($LASTEXITCODE -ne 0) { throw "El modelo tiene cambios sin migración, o el comando falló (código $LASTEXITCODE)." }
            }
        }
        finally { Pop-Location }
    }
}
