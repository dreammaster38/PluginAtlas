param([string]$Version = '1.0.0')
$ErrorActionPreference = 'Stop'
$app = Join-Path $PSScriptRoot 'src\PluginAtlas.App'
$publish = Join-Path $PSScriptRoot 'dist\publish'
$output = Join-Path $PSScriptRoot 'dist\setup'
if (Test-Path -LiteralPath $publish) { Remove-Item -LiteralPath $publish -Recurse -Force }

$options = @(
    '-c', 'Release', '-r', 'win-x64', '--self-contained', 'true', '-o', $publish
    '-p:Platform=x64', "-p:Version=$Version"
    # Ohne diese Option fehlen App.xbf und die .pri-Datei im Publish, und die App stürzt beim Start ab.
    '-p:EnableMsixTooling=true'
    # Die JSON-Dateien werden per Reflection gelesen, das verträgt kein Trimming.
    '-p:PublishTrimmed=false'
)
dotnet publish (Join-Path $app 'PluginAtlas.csproj') @options
if ($LASTEXITCODE) { throw 'Publish fehlgeschlagen.' }
foreach ($file in 'PluginAtlas.exe', 'PluginAtlas.pri', 'Native\PluginAtlas.Scanner.Native.exe', 'Native\VST3-SDK-LICENSE.txt') {
    if (!(Test-Path -LiteralPath (Join-Path $publish $file))) { throw "$file fehlt. Zuerst .\build-native.ps1 ausführen." }
}

Push-Location $PSScriptRoot
try {
    dotnet tool restore
    if ($LASTEXITCODE) { throw 'vpk konnte nicht wiederhergestellt werden.' }
    # Die packId ist zugleich der Installationsordner unter %LocalAppData%.
    # Sie darf nicht 'PluginAtlas' heißen, dort liegen die Nutzerdaten.
    dotnet vpk pack --packId PluginAtlasApp --packVersion $Version --packTitle 'Plugin Atlas' --packAuthors 'Plugin Atlas' `
        --packDir $publish --mainExe PluginAtlas.exe --icon (Join-Path $app 'Assets\PluginAtlas.ico') --runtime win-x64 --outputDir $output
    if ($LASTEXITCODE) { throw 'Setup konnte nicht erstellt werden.' }
}
finally { Pop-Location }
Get-ChildItem -LiteralPath $output -Filter *Setup.exe
