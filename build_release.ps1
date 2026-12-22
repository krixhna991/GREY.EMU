$ErrorActionPreference = "Stop"
$root = "D:\GREY.EMUproj"
$publishDir = "$root\publish"
$releasesDir = "$root\Releases"
$outputDir = "$root\Output"

Write-Host "1/4 Purani publish, Output aur Releases files delete ho rahi hain..." -ForegroundColor Yellow
foreach ($dir in @($publishDir, $releasesDir, $outputDir, "D:\GREY.EMU\publish")) {
    if (Test-Path $dir) { Remove-Item $dir -Recurse -Force }
}
New-Item -ItemType Directory -Path $releasesDir -Force | Out-Null

Write-Host "2/4 Fresh Release EXE publish ho rahi hai..." -ForegroundColor Cyan
dotnet publish "$root\GreyEmu.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o $publishDir

Write-Host "3/4 Fresh Portable ZIP ban rahi hai..." -ForegroundColor Cyan
Compress-Archive -Path "$publishDir\*" -DestinationPath "$releasesDir\GREY.EMU-Portable.zip" -Force

Write-Host "4/4 Inno Setup Wizard EXE compile ho rahi hai..." -ForegroundColor Cyan
$iss = "$root\installer.iss"
$issTxt = [IO.File]::ReadAllText($iss).Replace("D:\GREY.EMU\", "D:\GREY.EMUproj\")
[IO.File]::WriteAllText($iss, $issTxt)

$iscc = @(
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
    "C:\Program Files (x86)\Inno Setup 6\ISCC.exe",
    "C:\Program Files\Inno Setup 6\ISCC.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1

if ($iscc) {
    & $iscc "/O$releasesDir" $iss
} else {
    Write-Host "Inno Setup (ISCC.exe) nahi mila!" -ForegroundColor Red
}

Write-Host "`nDONE! Tumhari fresh files yahan ready hain ($releasesDir):" -ForegroundColor Green
Get-ChildItem $releasesDir | Format-Table Name, @{Name="Size (MB)";Expression={[math]::Round($_.Length/1MB, 2)}}, LastWriteTime