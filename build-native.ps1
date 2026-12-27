# Copyright (c) 2026 Thomas Guenther
#
# This Source Code Form is subject to the terms of the Mozilla Public
# License, v. 2.0. If a copy of the MPL was not distributed with this
# file, You can obtain one at https://mozilla.org/MPL/2.0/.
#
# See the "License" section in README.md for details.

param(
    [string]$SdkRoot = (Join-Path $PSScriptRoot '.cache\vst3sdk'),
    [ValidateSet('Debug', 'Release')][string]$Configuration = 'Release',
    [string]$CMake = 'cmake',
    [switch]$IncludeTests
)
$ErrorActionPreference = 'Stop'
if (!(Get-Command $CMake -ErrorAction SilentlyContinue) -and $CMake -eq 'cmake') {
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    if (Test-Path -LiteralPath $vswhere) {
        $found = & $vswhere -all -products '*' -find 'Common7\IDE\CommonExtensions\Microsoft\CMake\CMake\bin\cmake.exe'
        if ($found) { $CMake = @($found)[0] }
    }
}
$sdkCommit = '3cdf9ca5d1f5b1b21e0a86832aa4abe55607bd96'
if (!(Test-Path -LiteralPath (Join-Path $SdkRoot 'CMakeLists.txt'))) {
    git clone --no-checkout https://github.com/steinbergmedia/vst3sdk.git $SdkRoot
    if ($LASTEXITCODE) { throw 'SDK clone failed.' }
    git -C $SdkRoot checkout $sdkCommit
    if ($LASTEXITCODE) { throw 'SDK checkout failed.' }
}
$actualCommit = git -C $SdkRoot rev-parse HEAD
if ($LASTEXITCODE -or $actualCommit.Trim() -ne $sdkCommit) { throw "Expected VST3 SDK commit $sdkCommit." }
git -C $SdkRoot submodule update --init --depth 1 base cmake pluginterfaces public.sdk
if ($LASTEXITCODE) { throw 'SDK submodule update failed.' }
$nativeRoot = Join-Path $PSScriptRoot 'native'
$buildRoot = Join-Path $nativeRoot 'build'
$fixtures = if ($IncludeTests) { 'ON' } else { 'OFF' }
& $CMake -S $nativeRoot -B $buildRoot -G 'Visual Studio 18 2026' -A x64 "-DVST3_SDK_ROOT=$SdkRoot" "-DPLUGINATLAS_BUILD_TEST_FIXTURES=$fixtures"
if ($LASTEXITCODE) { throw 'Native configure failed.' }
$targets = @('PluginAtlas.Scanner.Native')
if ($IncludeTests) { $targets += @('MetadataFixture', 'HangFixture', 'CrashFixture') }
& $CMake --build $buildRoot --config $Configuration --target @targets -- /m:1 /nodeReuse:false
if ($LASTEXITCODE) { throw 'Native build failed.' }
$destination = Join-Path $PSScriptRoot 'src\PluginAtlas.App\Native'
New-Item -ItemType Directory -Path $destination -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $buildRoot "$Configuration\PluginAtlas.Scanner.Native.exe") -Destination $destination -Force
Copy-Item -LiteralPath (Join-Path $SdkRoot 'LICENSE.txt') -Destination (Join-Path $destination 'VST3-SDK-LICENSE.txt') -Force
Write-Output 'Native scanner ready. Build the .NET app to copy it to the application output.'

