# Builds both samples as packages, installs them, starts one after the other and reads the window of the second.
$ErrorActionPreference = 'Stop'
$project = 'samples/AppBridge.Sample/AppBridge.Sample.csproj'
$framework = 'net11.0-windows10.0.19041.0'
$work = Join-Path $env:RUNNER_TEMP 'exchange'

reg add 'HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock' /t REG_DWORD /f /v AllowDevelopmentWithoutDevLicense /d 1 | Out-Null
Add-Type -AssemblyName System.IO.Compression.FileSystem, UIAutomationClient, UIAutomationTypes, System.Windows.Forms, System.Drawing

function Install-Sample([string]$name) {
    # Out-Host, because everything else a function writes becomes its result.
    dotnet build $project -c Release -f $framework "-p:MauiTargetFrameworks=$framework" "-p:SampleApp=$name" -p:Platform=x64 -p:WindowsPackageType=MSIX `
        -p:GenerateAppxPackageOnBuild=true -p:AppxPackageSigningEnabled=false -p:AppxSymbolPackageEnabled=false -p:AppxBundle=Never `
        -p:SelfContained=true -p:WindowsAppSDKSelfContained=true "-p:AppxPackageDir=$work\$name\\" | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "The package $name could not be built." }

    # An unpacked package can be registered without a certificate.
    $package = Get-ChildItem "$work\$name" -Recurse -Include '*.msix' | Where-Object { $_.DirectoryName -notlike '*Dependencies*' } | Select-Object -First 1
    $folder = "$work\$name-app"
    [IO.Compression.ZipFile]::ExtractToDirectory($package.FullName, $folder)
    Remove-Item -LiteralPath "$folder\AppxBlockMap.xml", "$folder\[Content_Types].xml" -ErrorAction SilentlyContinue
    Add-AppxPackage -Register "$folder\AppxManifest.xml"
    $installed = Get-AppxPackage "com.agredoapplication.appbridge.$($name.ToLowerInvariant())"
    Write-Host "Installed $($installed.PackageFullName)"
    $installed
}

function Start-Sample($package) {
    Start-Process "shell:AppsFolder\$($package.PackageFamilyName)!App"
    Start-Sleep 20
}

function Read-Window([string]$title) {
    $root = [Windows.Automation.AutomationElement]::RootElement
    $byTitle = New-Object Windows.Automation.PropertyCondition ([Windows.Automation.AutomationElement]::NameProperty), $title
    $window = $root.FindFirst([Windows.Automation.TreeScope]::Children, $byTitle)
    if (-not $window) { throw "There is no window named $title." }
    $texts = New-Object Windows.Automation.PropertyCondition ([Windows.Automation.AutomationElement]::ControlTypeProperty), ([Windows.Automation.ControlType]::Text)
    ($window.FindAll([Windows.Automation.TreeScope]::Descendants, $texts) | ForEach-Object { $_.Current.Name }) -join "`n"
}

$one = Install-Sample 'One'
$two = Install-Sample 'Two'
Start-Sample $one
Write-Host "== One`n$(Read-Window 'Bridge One')"
Start-Sample $two
$shown = Read-Window 'Bridge Two'
Write-Host "== Two`n$shown"
Get-ChildItem "$env:LOCALAPPDATA\Publishers" -Recurse -File -ErrorAction SilentlyContinue | ForEach-Object { Write-Host "File $($_.FullName) $($_.Length)" }
Get-ChildItem "$env:LOCALAPPDATA\Packages\com.agredoapplication*" -Recurse -File -Filter '*.json' -ErrorAction SilentlyContinue | ForEach-Object { Write-Host "Private file $($_.FullName) $($_.Length)" }

if ($shown -notlike '*Bridge One was started*') { throw 'Two does not show the note of One.' }
if ($shown -notlike '*The setup is fine.*') { throw 'The setup is not complete.' }
