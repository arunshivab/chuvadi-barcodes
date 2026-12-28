# Chuvadi.Barcodes 0.2.0, shoot 2: name the photos from shot-list.tsv, in capture order.
#
# Reads incoming-P1 and incoming-P2 under the shoot folder, sorts each phone's photos by the
# camera's capture time (EXIF DateTimeOriginal, then SubSecTimeOriginal, then file name), and
# COPIES them into the photos folder under their shot-list names. The originals stay where they
# are. It stops, and copies nothing, if a count is off, a photo has no capture time, a file isn't
# a JPEG, or the photos folder already holds files.
#
# Windows PowerShell 5.x; no modules needed. Run:
#   powershell -ExecutionPolicy Bypass -File "<this file>"
# or pass -ShootDir to use another shoot folder.

param(
    [string]$ShootDir = "C:\Users\aruns\Documents\Chuvadi\chuvadi-barcodes-shoot2"
)

$ErrorActionPreference = "Stop"

function Get-UInt16([byte[]]$b, [int]$o, [bool]$le) {
    if ($le) { return [int]$b[$o] + 256 * [int]$b[$o + 1] }
    return 256 * [int]$b[$o] + [int]$b[$o + 1]
}

function Get-UInt32([byte[]]$b, [int]$o, [bool]$le) {
    if ($le) { return [long]$b[$o] + 256L * $b[$o + 1] + 65536L * $b[$o + 2] + 16777216L * $b[$o + 3] }
    return 16777216L * $b[$o] + 65536L * $b[$o + 1] + 256L * $b[$o + 2] + [long]$b[$o + 3]
}

# Returns the ASCII value of one tag in an IFD, or $null. $t is the TIFF header offset.
function Get-IfdAscii([byte[]]$b, [int]$t, [long]$ifd, [bool]$le, [int]$tag) {
    $at = $t + $ifd
    if ($at + 2 -gt $b.Length) { return $null }
    $n = Get-UInt16 $b $at $le
    for ($i = 0; $i -lt $n; $i++) {
        $e = $at + 2 + 12 * $i
        if ($e + 12 -gt $b.Length) { return $null }
        if ((Get-UInt16 $b $e $le) -ne $tag) { continue }
        $count = Get-UInt32 $b ($e + 4) $le
        if ($count -le 4) { $start = $e + 8 } else { $start = $t + (Get-UInt32 $b ($e + 8) $le) }
        if ($start + $count -gt $b.Length) { return $null }
        return [System.Text.Encoding]::ASCII.GetString($b, $start, $count).TrimEnd([char]0, ' ')
    }
    return $null
}

# Returns the offset value of one LONG tag in an IFD, or $null.
function Get-IfdLong([byte[]]$b, [int]$t, [long]$ifd, [bool]$le, [int]$tag) {
    $at = $t + $ifd
    if ($at + 2 -gt $b.Length) { return $null }
    $n = Get-UInt16 $b $at $le
    for ($i = 0; $i -lt $n; $i++) {
        $e = $at + 2 + 12 * $i
        if ($e + 12 -gt $b.Length) { return $null }
        if ((Get-UInt16 $b $e $le) -eq $tag) { return Get-UInt32 $b ($e + 8) $le }
    }
    return $null
}

# Capture time as a sortable string "yyyy:MM:dd HH:mm:ss.ffffff", or $null.
function Get-CaptureTime([string]$path) {
    $fs = [System.IO.File]::OpenRead($path)
    try {
        $len = [int][Math]::Min($fs.Length, 262144)
        $b = New-Object byte[] $len
        $read = 0
        while ($read -lt $len) {
            $r = $fs.Read($b, $read, $len - $read)
            if ($r -le 0) { break }
            $read += $r
        }
    } finally { $fs.Dispose() }
    if ($b.Length -lt 4 -or $b[0] -ne 0xFF -or $b[1] -ne 0xD8) { return $null }
    $p = 2
    while ($p + 4 -le $b.Length -and $b[$p] -eq 0xFF) {
        $marker = $b[$p + 1]
        $size = 256 * [int]$b[$p + 2] + [int]$b[$p + 3]
        if ($marker -eq 0xE1 -and $p + 10 -le $b.Length -and
            [System.Text.Encoding]::ASCII.GetString($b, $p + 4, 4) -eq "Exif") {
            $t = $p + 10
            if ($t + 8 -gt $b.Length) { return $null }
            $le = ($b[$t] -eq 0x49)
            $ifd0 = Get-UInt32 $b ($t + 4) $le
            $exif = Get-IfdLong $b $t $ifd0 $le 0x8769
            if ($null -eq $exif) { return $null }
            $dt = Get-IfdAscii $b $t $exif $le 0x9003
            if ([string]::IsNullOrEmpty($dt)) { return $null }
            $sub = Get-IfdAscii $b $t $exif $le 0x9291
            if ([string]::IsNullOrEmpty($sub)) { $sub = "0" }
            $sub = ($sub + "000000").Substring(0, 6)
            return "$dt.$sub"
        }
        if ($marker -eq 0xDA) { break }
        $p += 2 + $size
    }
    return $null
}

$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$list = Join-Path $here "shot-list.tsv"
$out = Join-Path $ShootDir "photos"

$shots = @{ "P1" = @(); "P2" = @() }
foreach ($line in [System.IO.File]::ReadAllLines($list, (New-Object System.Text.UTF8Encoding($false)))) {
    if ($line.StartsWith("#") -or $line.Length -eq 0) { continue }
    $f = $line.Split("`t")
    $shots[$f[0]] += , $f[8]
}

$problems = @()
$plan = @()
foreach ($phone in @("P1", "P2")) {
    $dir = Join-Path $ShootDir ("incoming-" + $phone)
    if (-not (Test-Path -LiteralPath $dir -PathType Container)) {
        $problems += "missing folder: $dir"
        continue
    }
    $files = @(Get-ChildItem -LiteralPath $dir -File)
    $others = @($files | Where-Object { $_.Extension -notmatch '^\.(jpg|jpeg)$' })
    foreach ($o in $others) { $problems += "$phone not a JPEG: $($o.Name) (set the camera to JPEG / 'Most Compatible', or export as JPEG)" }
    $jpegs = @($files | Where-Object { $_.Extension -match '^\.(jpg|jpeg)$' })
    $expected = $shots[$phone].Count
    if ($jpegs.Count -ne $expected) { $problems += "$phone has $($jpegs.Count) photos; the shot list has $expected" }
    $timed = @()
    foreach ($j in $jpegs) {
        $when = Get-CaptureTime $j.FullName
        if ($null -eq $when) { $problems += "$phone no capture time in: $($j.Name)" }
        else { $timed += , (New-Object PSObject -Property @{ When = $when; Name = $j.Name; Path = $j.FullName }) }
    }
    if ($problems.Count -eq 0) {
        $sorted = @($timed | Sort-Object -Property @{ Expression = "When" }, @{ Expression = "Name" })
        for ($i = 0; $i -lt $sorted.Count; $i++) {
            $plan += , (New-Object PSObject -Property @{ From = $sorted[$i].Path; FromName = $sorted[$i].Name; To = $shots[$phone][$i]; When = $sorted[$i].When; Phone = $phone })
        }
    }
}

if (Test-Path -LiteralPath $out) {
    if (@(Get-ChildItem -LiteralPath $out -Force).Count -gt 0) { $problems += "the photos folder is not empty: $out" }
}

if ($problems.Count -gt 0) {
    Write-Host "Nothing copied. Fix these first:" -ForegroundColor Red
    foreach ($p in $problems) { Write-Host "  $p" }
    exit 1
}

if (-not (Test-Path -LiteralPath $out)) { New-Item -ItemType Directory -Path $out | Out-Null }
foreach ($s in $plan) {
    Copy-Item -LiteralPath $s.From -Destination (Join-Path $out $s.To)
}
$map = Join-Path $ShootDir "rename-map.tsv"
$lines = @("# phone`tcapture time`tcamera file`tshot-list name") + @($plan | ForEach-Object { "{0}`t{1}`t{2}`t{3}" -f $_.Phone, $_.When, $_.FromName, $_.To })
[System.IO.File]::WriteAllText($map, ($lines -join "`n") + "`n", (New-Object System.Text.UTF8Encoding($false)))
Write-Host ("Copied {0} photos into {1}" -f $plan.Count, $out)
Write-Host ("Map of camera file to shot name: {0}" -f $map)
