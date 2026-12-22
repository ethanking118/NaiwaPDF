param([string]$OutputDirectory = (Join-Path $PSScriptRoot 'dist'))
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
& (Join-Path $root 'build.ps1') -SkipShortcut
[void][IO.Directory]::CreateDirectory($OutputDirectory)
$target=Join-Path $OutputDirectory 'NaiwaPDF-Setup-2.0.5-win-x64.exe'
$files=@('奶蛙文献翻译.exe','奶蛙文献翻译.exe.config','NaiwaPDF.ico','worker.py','literature.py','terms.py','glossary-template.csv','requirements.lock','project-url.txt','LICENSE','THIRD-PARTY-LICENSE.txt','NOTICE.md')
$res=foreach($f in $files){"/resource:$root\$f,$f"}
$compiler=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $compiler /nologo "/resource:$root\Naiwa-logo.png,Naiwa-logo.png" "/resource:$root\strings.json,strings.json" /target:winexe /platform:x64 /optimize+ /codepage:65001 /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll /reference:Microsoft.CSharp.dll "/win32icon:$root\NaiwaPDF.ico" "/win32manifest:$root\Setup.manifest" "/out:$target" $res "$root\Setup.cs" "$root\I18n.cs" "$root\HoneyField.cs" /reference:System.Web.Extensions.dll
if($LASTEXITCODE -ne 0){throw '安装包编译失败'}
$fixed=Join-Path $OutputDirectory 'NaiwaPDF-Setup.exe'
Copy-Item -LiteralPath $target -Destination $fixed -Force
$hash=(Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant()
Set-Content -LiteralPath (Join-Path $OutputDirectory 'SHA256SUMS.txt') -Value "$hash  $([IO.Path]::GetFileName($target))`n$hash  $([IO.Path]::GetFileName($fixed))" -Encoding ascii
Copy-Item -LiteralPath (Join-Path $root 'glossary-template.csv') -Destination $OutputDirectory -Force
