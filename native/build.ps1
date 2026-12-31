[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [string]$BuildDirectory = 'build'
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$build = Join-Path $root $BuildDirectory

function Find-CMake {
    $command = Get-Command cmake.exe -ErrorAction SilentlyContinue
    if ($command) { return $command.Source }
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    if (Test-Path -LiteralPath $vswhere) {
        $installation = & $vswhere -latest -products * -property installationPath | Select-Object -First 1
        if ($installation) {
            $bundled = Join-Path $installation 'Common7\IDE\CommonExtensions\Microsoft\CMake\CMake\bin\cmake.exe'
            if (Test-Path -LiteralPath $bundled) { return $bundled }
        }
    }
    throw 'CMake was not found. Install Visual Studio C++ CMake tools or add cmake.exe to PATH.'
}

$cmake = Find-CMake
if (-not (Test-Path -LiteralPath (Join-Path $build 'CMakeCache.txt'))) {
    & $cmake -S $root -B $build -A x64
    if ($LASTEXITCODE -ne 0) { throw "CMake configure failed with exit code $LASTEXITCODE." }
}
& $cmake --build $build --config $Configuration --parallel 1
if ($LASTEXITCODE -ne 0) { throw "CMake build failed with exit code $LASTEXITCODE." }
$hostDll = Join-Path $build "bin\$Configuration\Fluent.RRA.Air.Host.dll"
Write-Host "Host: $hostDll"
