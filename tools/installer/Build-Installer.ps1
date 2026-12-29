param(
    [string]$Configuration = 'Release',
    [string]$RuntimeIdentifier = 'win-x64',
    [string]$InnoCompiler = ''
)

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$publish = Join-Path $repo 'artifacts\installer\publish'
$output = Join-Path $repo 'artifacts\installer'
$project = Join-Path $repo 'src\LEOPARD\LEOPARD.csproj'
$script = Join-Path $PSScriptRoot 'LEOPARD.iss'

New-Item -ItemType Directory -Force -Path $publish, $output | Out-Null
dotnet publish $project -c $Configuration -r $RuntimeIdentifier --self-contained true -p:PublishSingleFile=false -o $publish
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish завершився з помилкою.' }

if (-not $InnoCompiler) {
    $command = Get-Command 'ISCC.exe' -ErrorAction SilentlyContinue
    if ($command) { $InnoCompiler = $command.Source }
    else {
        $candidates = @(
            (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'),
            (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'),
            (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe'),
            (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 7\ISCC.exe'),
            (Join-Path $env:ProgramFiles 'Inno Setup 7\ISCC.exe')
        )
        $InnoCompiler = $candidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    }
}
if (-not $InnoCompiler -or -not (Test-Path -LiteralPath $InnoCompiler -PathType Leaf)) {
    throw 'Опубліковано застосунок, але ISCC.exe не знайдений. Встанови Inno Setup 6 або передай -InnoCompiler з повним шляхом до ISCC.exe.'
}

$publishArg = '/DPublishDir=' + $publish
$outputArg = '/DInstallerOutput=' + $output
& $InnoCompiler $publishArg $outputArg $script
if ($LASTEXITCODE -ne 0) { throw 'Компілятор Inno Setup завершився з помилкою.' }
Write-Host "Готово: $(Join-Path $output 'LEOPARD-Setup-x64.exe')"
