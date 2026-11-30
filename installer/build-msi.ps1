# Forge — MSI build script (WiX v4.0.5)
# Builds the single-file Forge-Setup.msi from the add-in Release output.
#
# Usage:
#   powershell -ExecutionPolicy Bypass -File installer\build-msi.ps1
#   powershell -ExecutionPolicy Bypass -File installer\build-msi.ps1 -Inventor
#   powershell -ExecutionPolicy Bypass -File installer\build-msi.ps1 -Sign -CertThumbprint <sha1>
#
# Requires (on this machine): .NET SDK (to build the add-in if the DLL is missing) and the
# SolidWorks interop assemblies the add-in's csproj references (HintPath -> local SW install).
# WiX v4.0.5 is installed on demand as a global dotnet tool.
#
# Produces: dist\Forge-Setup-<version>.msi            (version read from installer\Product.wxs),
#       or: dist\Forge-Inventor-Setup-<version>.msi   with -Inventor (from Product.Inventor.wxs).

param(
    [string]$AddinOutput = '',
    [switch]$Inventor,
    [switch]$Sign,
    [string]$CertThumbprint,
    [string]$OutDir = '..\dist'
)

$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$WixVersion = '4.0.5'

function Exec([string]$exe, [string[]]$args) {
    Write-Host ">> $exe $($args -join ' ')" -ForegroundColor Cyan
    & $exe @args
    if ($LASTEXITCODE -ne 0) { throw "Command failed (exit $LASTEXITCODE): $exe $($args -join ' ')" }
}

function Write-ComponentGroupFragment([string]$SourceDir, [string]$OutFile, [string]$GroupId) {
    $files = @(Get-ChildItem -LiteralPath $SourceDir -Recurse -File -EA Stop | Where-Object { ($_.FullName -notmatch '\\runtimes\\') -and ($_.Extension -ne '.pdb') } | Sort-Object FullName)
    if (-not $files -or $files.Count -eq 0) { throw "No files harvested from $SourceDir - build the add-in first." }
    $rootFull = [System.IO.Path]::GetFullPath($SourceDir).TrimEnd('\', '/')
    $sanitize = { param([string]$s) $t = $s -replace '[^A-Za-z0-9_]', '_'; if ([string]::IsNullOrEmpty($t)) { $t = 'File' }; if ($t -match '^[0-9]') { $t = '_' + $t }; if ($t.Length -gt 50) { $t = $t.Substring(0, 50) }; $t }
    $allRelDirs = @{}
    $dirTree = @{}
    foreach ($f in $files) {
        $rel = $f.FullName.Substring($rootFull.Length + 1)
        $relDir = Split-Path $rel -Parent
        if ([string]::IsNullOrEmpty($relDir)) { continue }
        $parts = @($relDir -split '[\\/]')
        $acc = @()
        $node = $dirTree
        foreach ($p in $parts) {
            $acc += @($p)
            $cur = $acc -join '\'
            if (-not $allRelDirs.ContainsKey($cur)) { $allRelDirs[$cur] = $true }
            if (-not $node.ContainsKey($p)) { $node[$p] = @{} }
            $node = $node[$p]
        }
    }
    $dirIds = @{}
    $usedDir = @{}
    foreach ($cur in ($allRelDirs.Keys | Sort-Object)) {
        $safeD = & $sanitize $cur
        $base = "D_${GroupId}_${safeD}"
        if ($base.Length -gt 72) { $base = $base.Substring(0, 72) }
        $cand = $base
        $n = 2
        while ($usedDir.ContainsKey($cand)) { $suf = "_$n"; $t = $base; if (($t.Length + $suf.Length) -gt 72) { $t = $t.Substring(0, 72 - $suf.Length) }; $cand = "$t$suf"; $n++ }
        $usedDir[$cand] = $true
        $dirIds[$cur] = $cand
    }
    $usedComp = @{}
    $usedFile = @{}
    $entries = @()
    foreach ($f in $files) {
        $rel = $f.FullName.Substring($rootFull.Length + 1)
        $relDir = Split-Path $rel -Parent
        $safeR = & $sanitize $rel
        $cBase = "C_${GroupId}_${safeR}"
        if ($cBase.Length -gt 72) { $cBase = $cBase.Substring(0, 72) }
        $cCand = $cBase
        $n = 2
        while ($usedComp.ContainsKey($cCand)) { $suf = "_$n"; $t = $cBase; if (($t.Length + $suf.Length) -gt 72) { $t = $t.Substring(0, 72 - $suf.Length) }; $cCand = "$t$suf"; $n++ }
        $usedComp[$cCand] = $true
        $fBase = "F_${GroupId}_${safeR}"
        if ($fBase.Length -gt 72) { $fBase = $fBase.Substring(0, 72) }
        $fCand = $fBase
        $n = 2
        while ($usedFile.ContainsKey($fCand)) { $suf = "_$n"; $t = $fBase; if (($t.Length + $suf.Length) -gt 72) { $t = $t.Substring(0, 72 - $suf.Length) }; $fCand = "$t$suf"; $n++ }
        $usedFile[$fCand] = $true
        $dirId = 'INSTALLFOLDER'
        if (-not [string]::IsNullOrEmpty($relDir)) { $dirId = $dirIds[$relDir] }
        $entries += [pscustomobject]@{ FullName = $f.FullName; CompId = $cCand; FileId = $fCand; DirId = $dirId }
    }
    $settings = New-Object System.Xml.XmlWriterSettings
    $settings.Indent = $true
    $settings.Encoding = [System.Text.Encoding]::UTF8
    $w = [System.Xml.XmlWriter]::Create($OutFile, $settings)
    try {
        $w.WriteStartDocument()
        $w.WriteStartElement('Wix', 'http://wixtoolset.org/schemas/v4/wxs')
        $w.WriteStartElement('Fragment')
        if ($dirIds.Count -gt 0) {
            $w.WriteStartElement('DirectoryRef')
            $w.WriteAttributeString('Id', 'INSTALLFOLDER')
            $emitDirs = $null
            $emitDirs = {
                param([hashtable]$node, [string[]]$prefix)
                foreach ($dn in ($node.Keys | Sort-Object)) {
                    $crel = if ($prefix.Count -eq 0) { $dn } else { (($prefix + @($dn)) -join '\') }
                    $w.WriteStartElement('Directory')
                    $w.WriteAttributeString('Id', $dirIds[$crel])
                    $w.WriteAttributeString('Name', $dn)
                    & $emitDirs $node[$dn] (@($prefix) + @($dn))
                    $w.WriteEndElement()
                }
            }
            & $emitDirs $dirTree @()
            $w.WriteEndElement()
        }
        $w.WriteStartElement('ComponentGroup')
        $w.WriteAttributeString('Id', $GroupId)
        foreach ($e in $entries) {
            $w.WriteStartElement('Component')
            $w.WriteAttributeString('Id', $e.CompId)
            $w.WriteAttributeString('Directory', $e.DirId)
            $w.WriteStartElement('File')
            $w.WriteAttributeString('Id', $e.FileId)
            $w.WriteAttributeString('Source', $e.FullName)
            $w.WriteAttributeString('KeyPath', 'yes')
            $w.WriteEndElement()
            $w.WriteEndElement()
        }
        $w.WriteEndElement()
        $w.WriteEndElement()
        $w.WriteEndElement()
        $w.WriteEndDocument()
    }
    finally { $w.Close() }
    Write-Host "Harvested $($files.Count) file(s): $SourceDir -> $OutFile ($GroupId)"
}

if ($Inventor) {
    if ([string]::IsNullOrWhiteSpace($AddinOutput)) { $AddinOutput = '..\inventor\bin\x64\Release' }
    $dllName = 'Forge.Inventor.dll'
    $csproj  = Join-Path $here '..\inventor\Forge.Inventor.csproj'
    $frag    = Join-Path $here 'InventorFileComponents.wxs'
    $group   = 'InventorAddinFiles'
    $wixproj = Join-Path $here 'Forge.Inventor.Setup.wixproj'
    $msiBase = 'Forge-Inventor-Setup'
    $versionWxs = Join-Path $here 'Product.Inventor.wxs'
}
else {
    if ([string]::IsNullOrWhiteSpace($AddinOutput)) { $AddinOutput = '..\solidworks\bin\x64\Release' }
    $dllName = 'Forge.SolidWorks.dll'
    $csproj  = Join-Path $here '..\solidworks\Forge.SolidWorks.csproj'
    $frag    = Join-Path $here 'FileComponents.wxs'
    $group   = 'ForgeAddinFiles'
    $wixproj = Join-Path $here 'Forge.Setup.wixproj'
    $msiBase = 'Forge-Setup'
    $versionWxs = Join-Path $here 'Product.wxs'
}

# ---- 0. Resolve paths ----
$AddinOutput = [System.IO.Path]::GetFullPath((Join-Path $here $AddinOutput))
$OutDir      = [System.IO.Path]::GetFullPath((Join-Path $here $OutDir))

# ---- 1. Build the add-in if the DLL is missing ----
$dll = Join-Path $AddinOutput $dllName
if (-not (Test-Path $dll)) {
    Write-Host "$dllName not found at $AddinOutput - building the add-in (close SolidWorks first: DLL lock = MSB3027)..." -ForegroundColor Yellow
    Exec 'dotnet' @('build', $csproj, '-c', 'Release', '-p:Platform=x64')
}

# ---- 2. Ensure pinned WiX v4.0.5 CLI ----
if (-not (Get-Command wix -EA SilentlyContinue)) {
    Write-Host 'WiX v4 CLI not found - installing pinned global tool...' -ForegroundColor Yellow
    Exec 'dotnet' @('tool', 'install', '--global', 'wix', '--version', $WixVersion)
}
else {
    $installed = ((& wix --version 2>$null | Select-Object -First 1) ?? '').Trim()
    if ($installed -ne $WixVersion) {
        Write-Host "WiX v$installed found - updating to pinned v$WixVersion..." -ForegroundColor Yellow
        Exec 'dotnet' @('tool', 'update', '--global', 'wix', '--version', $WixVersion)
    }
}

# ---- 3. Harvest the add-in output into the fragment (regenerated each build; gitignored) ----
Write-ComponentGroupFragment -SourceDir $AddinOutput -OutFile $frag -GroupId $group

# ---- 4. Read the version from the product wxs (single source of truth) ----
$m = Select-String -Path $versionWxs -Pattern '<Package[^>]*Version="([^"]+)"' | Select-Object -First 1
$version = $m.Matches[0].Groups[1].Value
Write-Host "Installer version: $version"

# ---- 5. Build the MSI ----
Exec 'dotnet' @('build', $wixproj, '-c', 'Release')

# ---- 6. Locate the produced MSI ----
$msi = Get-ChildItem (Join-Path $here 'bin') -Recurse -Filter "$msiBase.msi" -EA Stop |
    Sort-Object LastWriteTime -Descending | Select-Object -First 1
if (-not $msi) { throw 'No .msi produced - inspect the WiX build output above.' }

# ---- 7. Copy to dist with versioned name ----
New-Item -ItemType Directory -Path $OutDir -Force | Out-Null
$dest = Join-Path $OutDir "$msiBase-$version.msi"
Copy-Item $msi.FullName $dest -Force
Write-Host "MSI ready: $dest" -ForegroundColor Green

# ---- 8. Optional Authenticode signing (self/corporate cert; SignPath OSS signs in CI instead) ----
if ($Sign) {
    if (-not $CertThumbprint) { throw '-Sign requires -CertThumbprint' }
    $signed = $dest -replace '\.msi$', '.signed.msi'
    Copy-Item $dest $signed -Force
    $signtool = Get-ChildItem 'C:\Program Files (x86)\Windows Kits\10\bin' -Recurse -Filter 'signtool.exe' -EA SilentlyContinue |
        Sort-Object FullName -Descending | Select-Object -First 1
    if (-not $signtool) { throw 'signtool.exe not found - install Windows SDK' }
    Exec $signtool.FullName @('sign', '/sha1', $CertThumbprint, '/tr', 'https://timestamp.digicert.com', '/td', 'SHA256', '/fd', 'SHA256', $signed)
    Write-Host "Signed: $signed" -ForegroundColor Green
}
