# Builds the program and puts dist\PixelWeather.zip together: what a friend needs, and nothing else.
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
& .\build.bat
if($LASTEXITCODE){ throw 'The build failed' }
Add-Type -AssemblyName System.IO.Compression,System.IO.Compression.FileSystem
New-Item -ItemType Directory -Force dist | Out-Null
$zip=[IO.Compression.ZipFile]::Open("$PSScriptRoot\dist\PixelWeather.new.zip",'Create')
foreach($f in @('bin\PixelWeather.exe','PixelWeather.exe'),@('bin\PixelWeatherTerminal.exe','PixelWeatherTerminal.exe'),@('docs\README-zip.txt','README.txt'),@('NOTICE.md','NOTICE.txt'),@('assets\OFL.txt','OFL.txt')){
  [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,"$PSScriptRoot\$($f[0])","PixelWeather/$($f[1])",'Optimal')
}
$zip.Dispose()
Move-Item -Force dist\PixelWeather.new.zip dist\PixelWeather.zip
Get-Item dist\PixelWeather.zip | Select-Object Name,Length
