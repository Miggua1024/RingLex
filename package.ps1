# Build a portable ZIP from an explicit list. No user profile or test data.
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
$stage = $null
try {
    & .\src\build.ps1
    $exe = (Resolve-Path .\src\RingLex.exe).Path
    $version = [Reflection.AssemblyName]::GetAssemblyName($exe).Version
    $manifest = [xml](Get-Content -Raw -Encoding UTF8 .\src\app.manifest)
    if ($version.ToString() -ne $manifest.assembly.assemblyIdentity.version) { throw 'Version mismatch.' }
    $name = 'RingLex-' + $version.ToString(2) + '-win64.zip'
    $out = New-Item -ItemType Directory -Path .\dist -Force
    $package = Join-Path $out.FullName $name
    $stage = (New-Item -ItemType Directory -Path (Join-Path $out.FullName ('stage-' + [guid]::NewGuid().ToString('N')))).FullName
    $dir = New-Item -ItemType Directory -Path (Join-Path $stage 'RingLex')
    $files = @($exe, '.\src\words.bin', '.\src\Dictionary-License.txt', '.\docs\使用说明.md', '.\LICENSE', '.\NOTICE.md')
    $files += '.\src\reverse.bin', '.\src\sounds.bin', '.\src\variants.bin', '.\src\Sound-Licenses.txt'
    foreach ($file in $files) { Copy-Item -LiteralPath $file -Destination $dir.FullName }
    Compress-Archive -LiteralPath $dir.FullName -DestinationPath $package -Force
    $verify = Join-Path $stage 'verify'
    Expand-Archive -LiteralPath $package -DestinationPath $verify
    foreach ($file in $files) {
        $copy = Join-Path $verify ('RingLex\' + [IO.Path]::GetFileName($file))
        if ((Get-FileHash -LiteralPath $file).Hash -ne (Get-FileHash -LiteralPath $copy).Hash) { throw "Mismatch in $file" }
    }
    if (@(Get-ChildItem -LiteralPath $verify -File -Recurse).Count -ne $files.Count) { throw 'Unexpected files in package.' }
    $digest = (Get-FileHash -LiteralPath $package -Algorithm SHA256).Hash.ToLowerInvariant()
    "$digest  $name" | Set-Content -LiteralPath "$package.sha256" -Encoding ascii
    Write-Output "$name  $digest"
} finally {
    try {
        if ($stage -and (Test-Path -LiteralPath $stage -PathType Container)) {
            $work = Get-Item -LiteralPath $stage -Force
            if ($work.Parent.FullName -ne $out.FullName -or $work.Name -notmatch '^stage-[0-9a-f]{32}$' -or $work.LinkType) {
                throw 'Unexpected package staging path.'
            }
            Remove-Item -LiteralPath $work.FullName -Recurse -Force
        }
    } finally { Pop-Location }
}
