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
    [ValidateSet('crear', 'levantar', 'pendientes', 'borrar', 'listar', 'restaurar')]
    [string]$Comando,

    [Parameter(Position = 1)]
    [string]$Nombre,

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

function Get-PartesDeCadena([string]$Cadena) {
    $partes = @{}
    foreach ($p in $Cadena.Split(';')) {
        if ($p -match '^\s*([^=]+?)\s*=(.*)$') { $partes[$Matches[1].ToLowerInvariant()] = $Matches[2] }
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
    $env:MYSQL_PWD = $partes.Clave
    try {
        $salida = & $mysql @argumentos -e $Sql
        if ($LASTEXITCODE -ne 0) { throw "Falló la consulta (código $LASTEXITCODE)." }
        return $salida
    }
    finally { Remove-Item Env:MYSQL_PWD -ErrorAction SilentlyContinue }
}

function Test-Base([string]$Base) {
    $existe = Invoke-Sql "SELECT COUNT(*) FROM information_schema.schemata WHERE schema_name = '$Base';"
    return ([int]$existe) -gt 0
}

function Get-BaseDeSesion([string]$NombreDeSesion) {
    if (-not $NombreDeSesion) { throw 'Falta el nombre de la sesión.' }
    if ($NombreDeSesion -notmatch '^[a-z0-9_]{1,40}$') {
        throw 'El nombre de la sesión lleva solo minúsculas, números y guion bajo (por ejemplo, partes).'
    }
    return "${BaseDeTrabajo}_$NombreDeSesion"
}

function Get-ArchivoTemporal([string]$Prefijo) {
    # Los volcados tienen datos personales: van a la carpeta temporal del usuario y se borran al terminar.
    return Join-Path ([IO.Path]::GetTempPath()) "$Prefijo-$PID-$([Guid]::NewGuid().ToString('N')).sql"
}

function Import-Volcado([string]$Ruta, [string]$Base) {
    Invoke-Sql "SET NAMES utf8mb4; source $($Ruta.Replace('\', '/'));" $Base | Out-Null
}

switch ($Comando) {
    'listar' {
        Invoke-Sql "SELECT schema_name FROM information_schema.schemata WHERE schema_name = '$BaseDeTrabajo' OR schema_name LIKE '${BaseDeTrabajo}\_%' ORDER BY schema_name;"
    }

    'crear' {
        $base = Get-BaseDeSesion $Nombre
        if (-not (Test-Base $BaseDeTrabajo)) { throw "No existe la base de trabajo $BaseDeTrabajo. Creala con: sesion.ps1 restaurar -Archivo <dump.sql>" }
        if (Test-Base $base) {
            if (-not $Reemplazar) { throw "Ya existe $base. Para empezar de nuevo, agregá -Reemplazar." }
            Invoke-Sql "DROP DATABASE ``$base``;"
        }
        $partes = Get-PartesDeCadena (Get-CadenaDeConexion)
        $dump = Get-Herramienta @('mariadb-dump', 'mysqldump')
        $temporal = Get-ArchivoTemporal "copia-$base"
        Write-Host "Copiando $BaseDeTrabajo en $base..."
        $env:MYSQL_PWD = $partes.Clave
        try {
            $argumentos = (Get-ArgumentosDeConexion $partes) + @('--single-transaction', '--routines', '--triggers', '--default-character-set=utf8mb4', "--result-file=$temporal", $BaseDeTrabajo)
            & $dump @argumentos
            if ($LASTEXITCODE -ne 0) { throw "Falló el volcado de $BaseDeTrabajo (código $LASTEXITCODE)." }
            Remove-Item Env:MYSQL_PWD -ErrorAction SilentlyContinue
            Invoke-Sql "CREATE DATABASE ``$base`` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;"
            Import-Volcado $temporal $base
        }
        finally {
            Remove-Item Env:MYSQL_PWD -ErrorAction SilentlyContinue
            Remove-Item $temporal -ErrorAction SilentlyContinue
        }
        Write-Host "Lista: $base"
    }

    'borrar' {
        $base = Get-BaseDeSesion $Nombre
        if (-not (Test-Base $base)) { Write-Host "No existe $base."; break }
        Invoke-Sql "DROP DATABASE ``$base``;"
        Write-Host "Borrada: $base"
    }

    'restaurar' {
        if (-not $Archivo -or -not (Test-Path $Archivo)) { throw 'Indicá el dump con -Archivo <ruta>.' }
        if (Test-Base $BaseDeTrabajo) {
            if (-not $Reemplazar) { throw "Ya existe $BaseDeTrabajo. Para reemplazarla, agregá -Reemplazar." }
            Invoke-Sql "DROP DATABASE ``$BaseDeTrabajo``;"
        }
        # Los dumps de producción usan utf8mb4_0900_ai_ci, que MariaDB 10.11 no conoce.
        $temporal = Get-ArchivoTemporal "restaurar-$BaseDeTrabajo"
        try {
            $lector = [IO.StreamReader]::new((Resolve-Path $Archivo).Path, [Text.UTF8Encoding]::new($false))
            $escritor = [IO.StreamWriter]::new($temporal, $false, [Text.UTF8Encoding]::new($false))
            try {
                while ($null -ne ($linea = $lector.ReadLine())) { $escritor.WriteLine($linea.Replace('utf8mb4_0900_ai_ci', 'utf8mb4_unicode_ci')) }
            }
            finally { $lector.Dispose(); $escritor.Dispose() }
            Invoke-Sql "CREATE DATABASE ``$BaseDeTrabajo`` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;"
            Write-Host "Restaurando $Archivo en $BaseDeTrabajo..."
            Import-Volcado $temporal $BaseDeTrabajo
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

        $env:ConnectionString = Set-BaseEnCadena (Get-CadenaDeConexion) $base
        $env:ASPNETCORE_ENVIRONMENT = 'Development'
        $env:ASPNETCORE_URLS = "http://localhost:$Puerto"
        Write-Host "Levantando $Raiz contra $base en http://$Nombre.localhost:$Puerto"
        dotnet run --project $ProyectoHost --no-launch-profile
    }

    'pendientes' {
        $base = Get-BaseDeSesion $Nombre
        if (-not (Test-Base $base)) { throw "No existe $base. Creala con: sesion.ps1 crear $Nombre" }
        $env:ConnectionString = Set-BaseEnCadena (Get-CadenaDeConexion) $base
        $env:ASPNETCORE_ENVIRONMENT = 'Development'
        Push-Location $Raiz
        try {
            dotnet ef migrations has-pending-model-changes --project FireForce.Data --startup-project FireForce.Core
            if ($LASTEXITCODE -ne 0) { throw "El modelo tiene cambios sin migración, o el comando falló (código $LASTEXITCODE)." }
        }
        finally { Pop-Location }
    }
}
