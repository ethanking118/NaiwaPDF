param([switch]$SkipShortcut)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$compiler = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) { throw '未找到 .NET Framework 64 位 C# 编译器。' }
$source = Join-Path $root 'NaiwaPDF.cs'
$exe = Join-Path $root '奶蛙文献翻译.exe'
$sprites=foreach($m in 'idle','dance','walk','laugh'){"/resource:$root\assets\$m.png,$m.png"}
& $compiler /nologo "/resource:$root\strings.json,strings.json" /target:winexe /optimize+ /codepage:65001 /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Security.dll /reference:System.Web.Extensions.dll "/win32icon:$root\NaiwaPDF.ico" "/win32manifest:$root\NaiwaPDF.manifest" "/out:$exe" $sprites "$root\Fields.cs" "$root\Companion.cs" $source "$root\Preferences.cs" "$root\I18n.cs" "$root\HoneyField.cs" "$root\Updater.cs"
if ($LASTEXITCODE -ne 0) { throw '编译失败。' }
Copy-Item -LiteralPath (Join-Path $root 'NaiwaPDF.config') -Destination ($exe + '.config') -Force
if (-not $SkipShortcut) {
    $desktop = [Environment]::GetFolderPath('Desktop')
    $shell = New-Object -ComObject WScript.Shell
    $shortcut = $shell.CreateShortcut((Join-Path $desktop '奶蛙文献翻译.lnk'))
    $shortcut.TargetPath = $exe
    $shortcut.IconLocation = "$exe,0"
    $shortcut.WorkingDirectory = $root
    $shortcut.Description = '奶蛙文献翻译'
    $shortcut.Save()
    $programs = [Environment]::GetFolderPath('Programs')
    $menu = $shell.CreateShortcut((Join-Path $programs '奶蛙文献翻译.lnk'))
    $menu.TargetPath = $exe
    $menu.IconLocation = "$exe,0"
    $menu.WorkingDirectory = $root
    $menu.Description = '奶蛙文献翻译'
    $menu.Save()
}
Write-Output "编译完成 $exe"
