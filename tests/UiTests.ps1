# Prüft die fertige EXE von außen: alle Schaltflächen, Tastatur, History, Fehlerfälle und Fenstergrößen.
# Aufruf: powershell -ExecutionPolicy Bypass -File tests\UiTests.ps1 [-ScreenshotDir <Ordner>]
# Die Eingaben gehen gezielt an das Testfenster; die History liegt in einem temporären Ordner.
param(
    [string]$Exe = (Join-Path $PSScriptRoot '..\dist\ModernCalculator.exe'),
    [string]$ScreenshotDir
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing
Add-Type -ReferencedAssemblies System.Drawing @'
using System; using System.Drawing; using System.Runtime.InteropServices;
public static class Native {
  [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr c);
  [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int t, int f);
  [DllImport("user32.dll")] public static extern int GetDpiForWindow(IntPtr h);
  [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr dc, int f);
  [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT r, int s);
  struct RECT { public int L, T, R, B; }
  public static void Init() { SetProcessDpiAwarenessContext(new IntPtr(-4)); }
  public static void Shot(IntPtr h, string file) {
    RECT r, v; GetWindowRect(h, out r); DwmGetWindowAttribute(h, 9, out v, 16);
    using (var b = new Bitmap(r.R - r.L, r.B - r.T)) {
      using (var g = Graphics.FromImage(b)) { var dc = g.GetHdc(); PrintWindow(h, dc, 2); g.ReleaseHdc(dc); }
      using (var c = b.Clone(new Rectangle(v.L - r.L, v.T - r.T, v.R - v.L, v.B - v.T), b.PixelFormat)) c.Save(file);
    }
  }
}
'@
[Native]::Init()

$script:failed = 0; $script:passed = 0
$history = Join-Path ([IO.Path]::GetTempPath()) ("ModernCalculator.UiTests\" + [guid]::NewGuid().ToString('N') + '\history.json')
$AE = [Windows.Automation.AutomationElement]; $Scope = [Windows.Automation.TreeScope]

function Start-App {
    $script:ready = $false
    $script:process = Start-Process $Exe -ArgumentList '--history', "`"$history`"" -PassThru
    for ($i = 0; $i -lt 100 -and $process.MainWindowHandle -eq 0; $i++) { Start-Sleep -Milliseconds 100; $process.Refresh() }
    $script:window = $process.MainWindowHandle
    for ($i = 0; $i -lt 100 -and -not $script:ready; $i++) { $script:root = $AE::FromHandle($window); $script:ready = (Find-All "Display").Count -gt 0; Start-Sleep -Milliseconds 100 }
}
function Stop-App { [void]$process.CloseMainWindow(); if (-not $process.WaitForExit(5000)) { $process.Kill() } }
function Find-All($id) { , ($root.FindAll($Scope::Descendants, (New-Object Windows.Automation.PropertyCondition($AE::AutomationIdProperty, $id)))) }
function Get-Text($id) { $e = Find-All $id; if ($e.Count) { $e[0].Current.Name } else { '' } }
function Invoke-Button($id, $index = 0) {
    $e = (Find-All $id)[$index]
    if ($null -eq $e) { throw "button not found: $id" }
    $e.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
}
function Click([string]$ids) { foreach ($id in $ids.Split(' ')) { if ($id -match '^\d$') { $id = "Digit$id" }; Invoke-Button $id } ; Start-Sleep -Milliseconds 60 }
function Send-Text([string]$text) { foreach ($c in $text.ToCharArray()) { [void][Native]::PostMessage($window, 0x102, [IntPtr][int]$c, [IntPtr]1) }; Start-Sleep -Milliseconds 120 }
function Send-Key([int]$vk, [int]$scan) {
    [void][Native]::PostMessage($window, 0x100, [IntPtr]$vk, [IntPtr](1 -bor ($scan -shl 16)))
    [void][Native]::PostMessage($window, 0x101, [IntPtr]$vk, [IntPtr]([int64]0xC0000001 -bor ($scan -shl 16))); Start-Sleep -Milliseconds 120
}
function Enter-Key { Send-Key 0x0D 0x1C }
function Escape-Key { Send-Key 0x1B 0x01 }
function Assert($name, $expected, $actual) {
    if ($expected -ceq $actual) { $script:passed++ } else { $script:failed++; Write-Host "FAIL  ${name}: expected <$expected> but got <$actual>" }
}
function Set-Size($w, $h) {
    $s = [Native]::GetDpiForWindow($window) / 96
    [void][Native]::SetWindowPos($window, [IntPtr]::Zero, 0, 0, [int]($w * $s), [int]($h * $s), 0x16); Start-Sleep -Milliseconds 400
}
function Save-Shot($name) { if ($ScreenshotDir) { [void](New-Item -ItemType Directory -Force $ScreenshotDir); [Native]::Shot($window, (Join-Path (Resolve-Path $ScreenshotDir) "$name.png")) } }

try {
    Start-App
    Assert 'start' '0' (Get-Text 'Display')

    # Jede Schaltfläche mindestens einmal
    $cases = @(
        @('1 2 3 4 5 6 7 8 9 0', '1,234,567,890'), @('1 2 Add 3 0 Equals', '42'), @('5 Subtract 8 Equals', '-3'),
        @('6 Multiply 7 Equals', '42'), @('1 Divide 8 Equals', '0.125'), @('2 0 0 Add 1 0 Percent Equals', '220'),
        @('7 ToggleSign', '-7'), @('0 DecimalPoint 1 Add 0 DecimalPoint 2 Equals', '0.3'), @('1 4 4 SquareRoot', '12'),
        @('1 2 Square', '144'), @('2 Power 1 0 Equals', '1,024'), @('8 Reciprocal', '0.125'), @('Pi', '3.1415926535897932385'),
        @('OpenParenthesis 2 Add 3 CloseParenthesis Multiply 4 Equals', '20'), @('5 Add 3 ClearEntry 4 Equals', '9'),
        @('1 2 3 Backspace', '12'), @('5 Divide 0 Equals', 'Cannot divide by zero'),
        @('9 ToggleSign SquareRoot', 'Cannot take the square root of a negative number'),
        @('9 Power 9 Power 9 Equals', 'Number is too large'))
    foreach ($case in $cases) { Click 'Clear'; Click $case[0]; Assert "click $($case[0])" $case[1] (Get-Text 'Display') }
    Click 'Clear'; Assert 'clear' '0' (Get-Text 'Display')

    # Tastatur
    foreach ($case in @(@('12+30', '42'), @('50-8', '42'), @('6*7', '42'), @('84/2', '42'), @('1,5+1.5', '3'), @('(1+2)*3', '9'), @('2^3', '8'), @('9876543210', '9,876,543,210'))) {
        Escape-Key; Send-Text $case[0]; Enter-Key; Assert "keys $($case[0])" $case[1] (Get-Text 'Display')
    }
    Send-Key 0x1B 0x01; Assert 'Escape' '0' (Get-Text 'Display')
    Send-Text '123'; Send-Key 0x08 0x0E; Assert 'Backspace' '12' (Get-Text 'Display')
    Send-Key 0x2E 0x53; Assert 'Delete' '0' (Get-Text 'Display')
    Send-Text '1.2.3'; Assert 'second decimal point' '1.23' (Get-Text 'Display')
    Escape-Key; Enter-Key; Assert 'empty input' 'Enter a number first' (Get-Text 'Notice')
    Send-Text '5+'; Enter-Key; Assert 'incomplete' 'Expression is incomplete' (Get-Text 'Notice')
    Escape-Key; Send-Text '5/0'; Enter-Key; Send-Text '7'; Assert 'recovers from error' '7' (Get-Text 'Display')
    # Enter rechnet auch dann, wenn eine andere Taste den Fokus hat
    Escape-Key; (Find-All 'Digit9')[0].SetFocus(); Start-Sleep -Milliseconds 150; Send-Text '2+2'; Enter-Key
    Assert 'Enter with focused button' '4' (Get-Text 'Display')

    # History: schmal (ausklappbar), Wiederverwendung, Neustart, breit (Seitenleiste), Löschen
    Assert 'history hidden when narrow' 0 (Find-All 'HistoryItem').Count
    Click 'HistoryToggle'; Start-Sleep -Milliseconds 300
    $count = (Find-All 'HistoryItem').Count
    Assert 'history has entries' $true ($count -gt 15)
    Save-Shot 'history-narrow'
    Invoke-Button 'HistoryItem' 1; Start-Sleep -Milliseconds 200
    Assert 'reuse result' '8' (Get-Text 'Display'); Assert 'reuse expression' ('2 ^ 3 =') (Get-Text 'Expression')
    Assert 'panel closes after use' 0 (Find-All 'HistoryItem').Count
    Send-Text '+1'; Enter-Key; Assert 'keyboard works after reuse' '9' (Get-Text 'Display')
    Stop-App; Assert 'exit code' 0 $process.ExitCode
    Start-App; Set-Size 720 660
    Assert 'history survives restart' ($count + 1) (Find-All 'HistoryItem').Count
    Click '5 Multiply'; Invoke-Button 'HistoryItem' 0; Click 'Equals'; Assert 'insert result into expression' '45' (Get-Text 'Display')
    Save-Shot 'main-wide'
    Click 'HistoryToggle'; Assert 'sidebar can be hidden' 0 (Find-All 'HistoryItem').Count
    Click 'HistoryToggle'

    # Fenstergrößen: alle Tasten müssen vollständig im Fenster liegen
    foreach ($size in @(@(320, 500), @(400, 660), @(619, 500), @(620, 500), @(1000, 560), @(1300, 900))) {
        Set-Size $size[0] $size[1]
        $bounds = $root.Current.BoundingRectangle; $keys = 0
        foreach ($b in $root.FindAll($Scope::Descendants, (New-Object Windows.Automation.PropertyCondition($AE::ClassNameProperty, 'KeypadView')))[0].FindAll($Scope::Children, [Windows.Automation.Condition]::TrueCondition)) {
            $r = $b.Current.BoundingRectangle
            if ($r.Width -gt 40 -and $r.Height -gt 25 -and $bounds.Contains($r)) { $keys++ }
        }
        Assert "28 visible keys at $($size -join 'x')" 28 $keys
        Click 'Clear 1 Divide 3 Equals'
        Save-Shot "size-$($size -join 'x')"
    }
    Set-Size 320 500; Click 'Clear 9 ToggleSign SquareRoot'; Save-Shot 'error-small'
    Set-Size 400 660; Escape-Key; Send-Text '1250*(1+19%)-(8+2)^2'; Enter-Key; Save-Shot 'main'
    Send-Text '5..'; Save-Shot 'notice'

    Set-Size 720 660; Click 'ClearHistory'; Assert 'history cleared' 0 (Find-All 'HistoryItem').Count
    Save-Shot 'history-empty'
    Stop-App; Start-App; Set-Size 720 660; Assert 'cleared after restart' 0 (Find-All 'HistoryItem').Count
}
finally { if ($process -and -not $process.HasExited) { Stop-App } }

Write-Host "$passed passed, $failed failed"
exit [int]($failed -gt 0)
