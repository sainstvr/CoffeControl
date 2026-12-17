param([switch]$Test, [string]$Capture)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$flags = @('/nologo','/optimize+','/codepage:65001','/r:System.Windows.Forms.dll','/r:System.Drawing.dll')
$wpf = Join-Path (Split-Path $compiler) 'WPF'
$flags += @("/lib:$wpf",'/r:PresentationFramework.dll','/r:PresentationCore.dll','/r:WindowsBase.dll','/r:System.Xaml.dll','/resource:src\coffee.png,coffee.png')
$source = @(Get-ChildItem src/*.cs | ForEach-Object FullName)
& $compiler @flags /target:winexe /out:CoffeeControl.Studio.exe @source
if ($LASTEXITCODE) {throw 'Compilation failed'}
if (!(Test-Path sales.csv)) {
    $generator = Start-Process -FilePath '.\CoffeeControl.Studio.exe' -ArgumentList '--generate sales.csv' -WindowStyle Hidden -Wait -PassThru
    if ($generator.ExitCode) {throw 'Generation failed'}
}
if ($Test) {
    $tester = Join-Path ([IO.Path]::GetTempPath()) ('CoffeeTest-' + [guid]::NewGuid() + '.exe')
    & $compiler @flags /target:exe /main:CoffeeControl.Tests "/out:$tester" @source (Resolve-Path 'tests/Tests.cs').Path
    if ($LASTEXITCODE) {throw 'Test compilation failed'}
    try {
        & $tester (Resolve-Path sales.csv).Path $Capture
        if ($LASTEXITCODE) {throw 'Tests failed'}
    } finally { Remove-Item -LiteralPath $tester }
}
