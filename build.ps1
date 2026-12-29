param(
    [string]$GameDirectory = 'C:\Program Files (x86)\Steam\steamapps\common\PEAK',
    [switch]$Test
)

$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$compiler = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$managed = Join-Path $GameDirectory 'PEAK_Data\Managed'
$build = Join-Path $PSScriptRoot 'build'
New-Item -ItemType Directory -Path $build -Force | Out-Null

function Build-Assembly([string[]]$Options, [string[]]$Sources) {
    & $compiler /nologo /codepage:65001 /optimize+ /warnaserror+ $Options $Sources
    if ($LASTEXITCODE) { throw 'Build failed.' }
}

$references = foreach ($assembly in @(
    'mscorlib', 'System', 'System.Core', 'netstandard', 'UnityEngine',
    'UnityEngine.CoreModule', 'UnityEngine.IMGUIModule', 'UnityEngine.UIModule',
    'UnityEngine.TextRenderingModule', 'UnityEngine.UI', 'UnityEngine.UIElementsModule',
    'Unity.TextMeshPro', 'Unity.InputSystem', 'PhotonUnityNetworking',
    'PhotonRealtime', 'Photon3Unity3D', 'Zorro.Core.Runtime', 'Zorro.ControllerSupport',
    'UnityEngine.PhysicsModule', 'UnityEngine.ImageConversionModule', 'Assembly-CSharp'
)) { "/r:$managed\$assembly.dll" }
$runtime = Join-Path $build 'PeakStaminaRuntime.dll'
$icons = @('/resource:Assets\Food.png,Food.png', '/resource:Assets\Luggage.png,Luggage.png')
$runtimeOptions = @('/noconfig','/nostdlib','/target:library',"/out:$runtime") + $references + $icons
$shared = @(Get-ChildItem -LiteralPath 'Shared' -Filter '*.cs' -File | Sort-Object Name | Select-Object -ExpandProperty FullName)
$components = @(Get-ChildItem -LiteralPath 'Runtime' -Filter '*.cs' -File | Sort-Object Name | Select-Object -ExpandProperty FullName)
Build-Assembly $runtimeOptions ($shared + $components)
$hash = (Get-FileHash -LiteralPath "$managed\Assembly-CSharp.dll" -Algorithm SHA256).Hash
Set-Content -LiteralPath "$build\reference.txt" -Value $hash -Encoding ascii
$desktop = @(Get-ChildItem -LiteralPath 'Desktop' -File -Filter '*.cs' | Select-Object -ExpandProperty FullName)
$options = @('/platform:x64', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll',
    '/r:System.Runtime.Serialization.dll', '/r:System.Xml.Linq.dll',
    "/resource:$runtime,runtime", "/resource:$build\reference.txt,reference", '/resource:LICENSE,license')
$exe = Join-Path $build 'PeakStamina.exe'
Build-Assembly ($options + @('/target:winexe',"/out:$exe")) $desktop
if ($Test) {
    $runner = Join-Path $build 'Tests.exe'
    $tests = @(Get-ChildItem -LiteralPath 'Tests' -File -Filter '*.cs' | Select-Object -ExpandProperty FullName)
    $tested = @('Runtime\StaminaMode.cs', 'Runtime\PlayerRoster.cs', 'Runtime\FoodRules.cs',
        'Runtime\ItemCatalog.cs', 'Runtime\ItemOverlay.cs')
    Build-Assembly ($options + $icons + @('/main:PeakStamina.Tests',"/out:$runner")) ($desktop + $tests + $shared + $tested)
    & $runner $GameDirectory $build
    if ($LASTEXITCODE) { throw 'Tests failed.' }
}
Copy-Item -LiteralPath $exe -Destination (Join-Path $PSScriptRoot 'PeakStamina.exe') -Force
Write-Output 'Built PeakStamina.exe'
