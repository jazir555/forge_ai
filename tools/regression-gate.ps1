<#
.SYNOPSIS
  ForgeAI regression gate — full-matrix build + panel + Onshape checks.

.DESCRIPTION
  Future waves must pass this gate before shipping. It runs, in order:

    1-4. SolidWorks builds (Forge.SolidWorks.csproj, --no-incremental):
           Debug, Release, Debug -p:Platform=x64, Release -p:Platform=x64
    5-6. Inventor builds (Forge.Inventor.csproj, -p:Platform=x64, --no-incremental):
           Debug, Release
    7.   Panel JS syntax check: extracts the single inline <script> from
         solidworks/panel.html and runs `node --check` on it.
    8.   Six-copy panel.html hash sweep: every built panel.html copy
           (solidworks/bin/[x64/]<cfg>/panel.html,
            inventor/bin/x64/<cfg>/panel.html) must hash-match the source.
    9.   Onshape type check: `npx --yes tsc --noEmit -p onshape`.

  SAFETY: this script NEVER closes SolidWorks. If sldworks.exe is running,
  every dotnet build is redirected to a temp -o directory so the real bin/
  outputs (potentially locked by a loaded add-in) are untouched.

  Dependency-free: dotnet / node / npx only. No modules, no installs.

  Prints PASS/FAIL per gate with the Warning(s)/Error(s) lines and exits
  nonzero if any gate fails.

.EXAMPLE
  pwsh -File tools/regression-gate.ps1
#>
[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Continue'

$RepoRoot = Resolve-Path (Join-Path $PSScriptRoot '..')
Set-Location $RepoRoot

$script:GateResults = @()   # @{ Name=; Pass=; Detail= }

function Add-GateResult {
    param([string]$Name, [bool]$Pass, [string]$Detail = '')
    $script:GateResults += [pscustomobject]@{ Name = $Name; Pass = $Pass; Detail = $Detail }
    $status = if ($Pass) { 'PASS' } else { 'FAIL' }
    Write-Host ''
    Write-Host "[$status] $Name" -ForegroundColor ($(if ($Pass) { 'Green' } else { 'Red' }))
    if ($Detail -ne '') { Write-Host $Detail }
}

function Get-SummaryLines {
    # Pull the MSBuild "Warning(s)"/"Error(s)" summary lines out of captured output.
    param([array]$Output)
    $hits = @($Output | Select-String -Pattern '\d+\s+(Warning\(s\)|Error\(s\)|Errors?)' | ForEach-Object { $_.Line.Trim() } | Select-Object -Unique)
    if ($hits.Count -eq 0) { return '(no Warning(s)/Error(s) summary lines captured)' }
    return ($hits -join "`n")
}

function Invoke-NativeGate {
    # Runs one native command, records PASS/FAIL. Returns $true on success.
    param(
        [string]$Name,
        [string]$FileName,
        [string[]]$Arguments
    )
    Write-Host ''
    Write-Host "=== GATE: $Name ===" -ForegroundColor Cyan
    Write-Host "> $FileName $($Arguments -join ' ')"
    $out = & $FileName @Arguments 2>&1
    $code = $LASTEXITCODE
    $summary = Get-SummaryLines -Output @($out)
    $tail = @($out) | Select-Object -Last 5 | ForEach-Object { "$_" }
    $detail = "exit=$code`n$summary"
    if ($tail.Count -gt 0) { $detail += "`n--- last output ---`n" + ($tail -join "`n") }
    Add-GateResult -Name $Name -Pass ($code -eq 0) -Detail $detail
    return ($code -eq 0)
}

# ---------------------------------------------------------------- safety ---
$swProcs = @(Get-Process -Name 'sldworks' -ErrorAction SilentlyContinue)
$SwRunning = $swProcs.Count -gt 0
$TempBuildRoot = $null
if ($SwRunning) {
    $TempBuildRoot = Join-Path ([System.IO.Path]::GetTempPath()) 'forge-regression-gate'
    Write-Host "SolidWorks (sldworks.exe, PID(s): $($swProcs.Id -join ', ')) is RUNNING." -ForegroundColor Yellow
    Write-Host "Builds will redirect to temp -o directories under: $TempBuildRoot" -ForegroundColor Yellow
    Write-Host 'Real bin/ outputs will NOT be touched. SolidWorks will NOT be closed.' -ForegroundColor Yellow
}
else {
    Write-Host 'SolidWorks is not running — building to the real bin/ outputs.' -ForegroundColor Cyan
}

function Invoke-BuildGate {
    param([string]$Name, [string]$Project, [string]$Config, [string]$Platform)
    $args = @('build', $Project, '-c', $Config)
    if ($Platform -ne '') { $args += @("-p:Platform=$Platform") }
    if ($TempBuildRoot) {
        $safe = ($Name -replace '[^A-Za-z0-9]+', '-').Trim('-')
        $outDir = Join-Path $TempBuildRoot $safe
        $args += @('-o', $outDir)
    }
    $args += '--no-incremental'
    return (Invoke-NativeGate -Name $Name -FileName 'dotnet' -Arguments $args)
}

# ------------------------------------------------------------ 1-6. builds ---
# Researched in the .csproj files (AppendTargetFrameworkToOutputPath=false,
# Platforms=x64 on both): a build WITHOUT -p:Platform=x64 lands in
# bin/<cfg>/, a build WITH -p:Platform=x64 lands in bin/x64/<cfg>/. The
# Inventor project always builds x64 and copies ../solidworks/panel.html to
# its own output as panel.html (CopyToOutputDirectory=PreserveNewest), so the
# six-copy hash sweep below covers both add-ins x both configs x both SW
# platform flavors.
Invoke-BuildGate -Name 'SW Debug (AnyCPU -> bin/Debug)'            -Project 'solidworks/Forge.SolidWorks.csproj' -Config 'Debug'   -Platform ''
Invoke-BuildGate -Name 'SW Release (AnyCPU -> bin/Release)'        -Project 'solidworks/Forge.SolidWorks.csproj' -Config 'Release' -Platform ''
Invoke-BuildGate -Name 'SW Debug x64 (-> bin/x64/Debug)'          -Project 'solidworks/Forge.SolidWorks.csproj' -Config 'Debug'   -Platform 'x64'
Invoke-BuildGate -Name 'SW Release x64 (-> bin/x64/Release)'      -Project 'solidworks/Forge.SolidWorks.csproj' -Config 'Release' -Platform 'x64'
Invoke-BuildGate -Name 'Inventor Debug x64 (-> bin/x64/Debug)'    -Project 'inventor/Forge.Inventor.csproj'     -Config 'Debug'   -Platform 'x64'
Invoke-BuildGate -Name 'Inventor Release x64 (-> bin/x64/Release)' -Project 'inventor/Forge.Inventor.csproj'    -Config 'Release' -Platform 'x64'

# ------------------------------------------------- 7. panel JS syntax check ---
Write-Host ''
Write-Host '=== GATE: Panel JS syntax (node --check on inline <script>) ===' -ForegroundColor Cyan
$panelSrc = Join-Path $RepoRoot 'solidworks/panel.html'
try {
    $html = [System.IO.File]::ReadAllText($panelSrc)
    $opens = [regex]::Matches($html, '<script(?=[\s>])[^>]*>', 'IgnoreCase')
    $closes = [regex]::Matches($html, '</script\s*>', 'IgnoreCase')
    if ($opens.Count -ne 1 -or $closes.Count -ne 1) {
        throw "expected exactly one inline <script>...</script>; found $($opens.Count) opening and $($closes.Count) closing tag(s)."
    }
    if ($opens[0].Value -match '(?i)\bsrc\s*=') {
        throw 'the single <script> tag references an external src=; gate requires one INLINE script.'
    }
    $js = $html.Substring($opens[0].Index + $opens[0].Length, $closes[0].Index - ($opens[0].Index + $opens[0].Length))
    if ([string]::IsNullOrWhiteSpace($js)) { throw 'inline <script> body is empty.' }
    $tmpDir = Join-Path ([System.IO.Path]::GetTempPath()) 'forge-regression-gate'
    New-Item -ItemType Directory -Path $tmpDir -Force | Out-Null
    $tmpJs = Join-Path $tmpDir 'panel-inline.js'
    [System.IO.File]::WriteAllText($tmpJs, $js)
    $nodeOut = & node --check $tmpJs 2>&1
    $nodeCode = $LASTEXITCODE
    $detail = "extracted $($js.Length) chars from solidworks/panel.html -> $tmpJs`nexit=$nodeCode"
    if (@($nodeOut).Count -gt 0) { $detail += "`n" + ((@($nodeOut) | ForEach-Object { "$_" }) -join "`n") }
    Add-GateResult -Name 'Panel JS syntax (node --check)' -Pass ($nodeCode -eq 0) -Detail $detail
}
catch {
    Add-GateResult -Name 'Panel JS syntax (node --check)' -Pass $false -Detail "$_"
}

# ------------------------------------------------- 8. six-copy hash sweep ---
Write-Host ''
Write-Host '=== GATE: panel.html six-copy hash sweep ===' -ForegroundColor Cyan
$copies = @(
    'solidworks/bin/Debug/panel.html',
    'solidworks/bin/Release/panel.html',
    'solidworks/bin/x64/Debug/panel.html',
    'solidworks/bin/x64/Release/panel.html',
    'inventor/bin/x64/Debug/panel.html',
    'inventor/bin/x64/Release/panel.html'
)
$hashLines = @()
$hashOk = $true
try {
    $srcHash = (Get-FileHash -LiteralPath $panelSrc -Algorithm SHA256).Hash
    $hashLines += "source solidworks/panel.html  SHA256=$srcHash"
    foreach ($rel in $copies) {
        $full = Join-Path $RepoRoot $rel
        if (-not (Test-Path -LiteralPath $full)) {
            $hashLines += "MISSING  $rel"
            $hashOk = $false
            continue
        }
        $h = (Get-FileHash -LiteralPath $full -Algorithm SHA256).Hash
        if ($h -eq $srcHash) { $hashLines += "MATCH    $rel" }
        else { $hashLines += "MISMATCH $rel  SHA256=$h"; $hashOk = $false }
    }
    if ($TempBuildRoot) {
        # SW was running: fresh builds went to temp dirs, so also verify the
        # temp-built copies prove the current source still copies cleanly.
        $tempCopies = @(Get-ChildItem -LiteralPath $TempBuildRoot -Recurse -Filter 'panel.html' -ErrorAction SilentlyContinue)
        if ($tempCopies.Count -eq 0) { $hashLines += 'NOTE: no temp-built panel.html found (builds may have failed above).' }
        foreach ($t in $tempCopies) {
            $h = (Get-FileHash -LiteralPath $t.FullName -Algorithm SHA256).Hash
            $leaf = $t.FullName.Substring($TempBuildRoot.Length).TrimStart('\', '/')
            if ($h -eq $srcHash) { $hashLines += "MATCH    [temp] $leaf" }
            else { $hashLines += "MISMATCH [temp] $leaf  SHA256=$h"; $hashOk = $false }
        }
        $hashLines += 'NOTE: SolidWorks was running — real bin/ copies were not rebuilt this run; mismatches there mean stale outputs, not this source.'
    }
}
catch {
    $hashLines += "ERROR: $_"
    $hashOk = $false
}
Add-GateResult -Name 'panel.html hash sweep (6 copies match source)' -Pass $hashOk -Detail ($hashLines -join "`n")

# ------------------------------------------------------- 9. Onshape tsc ---
# Prescribed check is `npx tsc --noEmit -p onshape`.
# Two environment realities are handled here (both verified on this box):
#   a) Bare `npx tsc` resolves tsc from onshape/node_modules. On a fresh
#      checkout (no node_modules) there is no `tsc` package on npm, so npx
#      fails with a packaging 404 — the fallback then uses the `typescript`
#      package (the repo's devDependency, which provides the tsc binary) so
#      the gate still performs a REAL type check instead of failing on
#      packaging. (Type errors look like `src/....ts(..): error TS....` and
#      are never mistaken for packaging failures, which always print an
#      `npm error` line.)
#   b) This box's `npx.ps1` shim re-parses the command line with string
#      surgery that corrupts `& npx ...` invocations from inside a script
#      (`"& npx ...".Substring(3)` yields `px ...`, so npx tries to run a
#      package literally named `px`). The `.cmd` shim is likewise broken
#      (it points at a nonexistent px-cli.js). Both are bypassed by invoking
#      npm's real npx CLI directly: `node <nodejs>/node_modules/npm/bin/
#      npx-cli.js <same args as npx would get>`. Still dependency-free
#      (node ships npm/npx-cli.js), just shim-proof.
Write-Host ''
Write-Host '=== GATE: Onshape tsc --noEmit ===' -ForegroundColor Cyan
$nodeExe = (Get-Command node -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty Source)
if (-not $nodeExe) { $nodeExe = 'node' }
$npxCli = Join-Path (Split-Path $nodeExe -Parent) 'node_modules/npm/bin/npx-cli.js'
$tscPass = $false
$tscDetail = ''
if (-not (Test-Path -LiteralPath $npxCli)) {
    $tscDetail = "ERROR: npx CLI not found at $npxCli (node at $nodeExe)."
}
else {
    $tscVariants = @(
        @{ Label = 'npx tsc (prescribed)'; Args = @('--yes', 'tsc', '--noEmit', '-p', 'onshape') },
        @{ Label = 'npx -p typescript tsc (fresh-checkout fallback)'; Args = @('--yes', '-p', 'typescript', 'tsc', '--noEmit', '-p', 'onshape') }
    )
    foreach ($v in $tscVariants) {
        Write-Host "> node npx-cli.js $($v.Args -join ' ')  [variant: $($v.Label)]"
        $tscOut = & node $npxCli @($v.Args) 2>&1
        $tscCode = $LASTEXITCODE
        $text = (@($tscOut) | ForEach-Object { "$_" }) -join "`n"
        $tscDetail += "--- variant $($v.Label) (exit=$tscCode) ---`n$text`n"
        # An `npm error` line means npx itself failed (package/exe resolution),
        # not a tsc type error — try the next variant.
        if ($text -match 'npm error' -and $tscCode -ne 0) { continue }
        $tscPass = ($tscCode -eq 0)
        break
    }
    $tscDetail = $tscDetail.Trim()
}
Add-GateResult -Name 'Onshape tsc --noEmit' -Pass $tscPass -Detail $tscDetail

# ----------------------------------------------------------------- summary ---
Write-Host ''
Write-Host '================ REGRESSION GATE SUMMARY ================' -ForegroundColor White
$failed = @($script:GateResults | Where-Object { -not $_.Pass })
foreach ($r in $script:GateResults) {
    $s = if ($r.Pass) { 'PASS' } else { 'FAIL' }
    Write-Host "[$s] $($r.Name)" -ForegroundColor ($(if ($r.Pass) { 'Green' } else { 'Red' }))
}
Write-Host "Result: $($script:GateResults.Count - $failed.Count)/$($script:GateResults.Count) gates passed." -ForegroundColor ($(if ($failed.Count -eq 0) { 'Green' } else { 'Red' }))
if ($failed.Count -gt 0) {
    Write-Host 'REGRESSION GATE: FAIL' -ForegroundColor Red
    exit 1
}
Write-Host 'REGRESSION GATE: PASS' -ForegroundColor Green
exit 0
