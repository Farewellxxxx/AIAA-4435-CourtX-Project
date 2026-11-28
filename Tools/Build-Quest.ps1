param(
    [string]$EditorPath,
    [string]$StageRoot = (Join-Path ([IO.Path]::GetTempPath()) 'CourtX-Quest-Build'),
    [string]$OutputPath,
    [string]$ExecuteMethod = 'FiveQuestBuild.Build',
    [switch]$GripTrial
)

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$editor = & (Join-Path $PSScriptRoot 'Get-UnityEditor.ps1') -EditorPath $EditorPath
$source = Join-Path $repo 'Unity'
$stage = [IO.Path]::GetFullPath($StageRoot).TrimEnd('\', '/')
$project = Join-Path $stage 'Unity'
$marker = Join-Path $stage 'courtx-quest-stage.txt'
if (Test-Path -LiteralPath $stage) {
    if (!(Test-Path -LiteralPath $marker) -or (Get-Content -LiteralPath $marker -Raw).Trim() -ne $repo) {
        throw "Choose a new staging directory or one created by this checkout: $stage"
    }
} else {
    New-Item -ItemType Directory -Path $stage | Out-Null
    [IO.File]::WriteAllText($marker, $repo)
}
$packageId = 'com.courtx.fiveplayer.quest'
$appLabel = 'CourtX Quest'
$versionName = '0.7.2'
$defines = 'COURTX_QUEST'
$fileName = 'CourtX-Quest.apk'
if ($GripTrial) {
    $packageId += '.grip'
    $appLabel += ' Grip'
    $versionName = '0.7.4'
    $defines += ';COURTX_QUEST_GRIP'
    $fileName = 'CourtX-Quest-Grip.apk'
}
if (!$OutputPath) { $OutputPath = Join-Path $repo "Preview/Playtests/Quest/$fileName" }
$OutputPath = [IO.Path]::GetFullPath($OutputPath)
$env:COURTX_QUEST_APK = $OutputPath

# Use a separate project and its own Library so XR settings and imports remain local to this build.
$utf8 = New-Object System.Text.UTF8Encoding($false)
foreach ($folder in @('Assets', 'ProjectSettings', 'Packages')) {
    New-Item -ItemType Directory -Force -Path (Join-Path $project $folder) | Out-Null
}
function Copy-Tree([string]$From, [string]$To) {
    & robocopy $From $To /E /NFL /NDL /NJH /NJS /NP /R:2 /W:1 | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "Could not copy $From to $To (robocopy $LASTEXITCODE)." }
}
Copy-Tree (Join-Path $source 'Assets') (Join-Path $project 'Assets')
Copy-Item -LiteralPath (Join-Path $repo 'Tools/QuestGlyphs/FiveQuestGlyphs.bytes') -Destination (Join-Path $project 'Assets/CourtX/Resources/FiveQuestGlyphs.bytes') -Force
Copy-Tree (Join-Path $repo 'ThirdPartyNotices') (Join-Path $stage 'ThirdPartyNotices')
Copy-Tree (Join-Path $source 'ProjectSettings') (Join-Path $project 'ProjectSettings')
$projectSettingsPath = Join-Path $project 'ProjectSettings/ProjectSettings.asset'
$settings = Get-Content -LiteralPath (Join-Path $source 'ProjectSettings/ProjectSettings.asset') -Raw
if ($settings -notmatch '(?m)^  scriptingDefineSymbols: \{\}\s*$') {
    throw 'The source project has custom scripting defines. Merge COURTX_QUEST into the Android defines.'
}
$settings = $settings -replace 'scriptingDefineSymbols: \{\}', "scriptingDefineSymbols:`n    Android: $defines"
$settings = $settings -replace 'activeInputHandler: [0-9]+', 'activeInputHandler: 2'
[IO.File]::WriteAllText($projectSettingsPath, $settings, $utf8)

$manifest = Get-Content -LiteralPath (Join-Path $source 'Packages/manifest.json') -Raw | ConvertFrom-Json
$archives = Join-Path (Split-Path -Parent $editor) 'Data/Resources/PackageManager/Editor'
$questPackages = [ordered]@{
    'com.unity.modules.androidjni' = '1.0.0'
    'com.unity.xr.openxr' = '1.14.3'
    'com.unity.xr.management' = '4.4.0'
    'com.unity.xr.core-utils' = '2.5.2'
    'com.unity.xr.legacyinputhelpers' = '2.1.12'
    'com.unity.inputsystem' = '1.14.0'
}
foreach ($name in $questPackages.Keys) {
    $version = $questPackages[$name]
    $archive = Join-Path $archives "$name-$version.tgz"
    $value = if (Test-Path -LiteralPath $archive) { 'file:' + $archive.Replace('\', '/') } else { $version }
    $manifest.dependencies | Add-Member -MemberType NoteProperty -Name $name -Value $value -Force
}
[IO.File]::WriteAllText((Join-Path $project 'Packages/manifest.json'), ($manifest | ConvertTo-Json -Depth 8), $utf8)

# A local release signer can be supplied using the same environment variables as the phone build.
# The optional Windows credential file is protected by DPAPI; never put its contents on the command line.
$localSigner = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'CourtX/AndroidSigning'
if ($ExecuteMethod -eq 'FiveQuestBuild.Build' -and !$env:COURTX_ANDROID_KEYSTORE -and
        (Test-Path -LiteralPath (Join-Path $localSigner 'courtx-release.credential.xml'))) {
    $credential = Import-Clixml -LiteralPath (Join-Path $localSigner 'courtx-release.credential.xml')
    $env:COURTX_ANDROID_KEYSTORE = Join-Path $localSigner 'courtx-release.p12'
    $env:COURTX_ANDROID_KEY_ALIAS = $credential.UserName
    $env:COURTX_ANDROID_STORE_PASSWORD = $credential.GetNetworkCredential().Password
    $env:COURTX_ANDROID_KEY_PASSWORD = $env:COURTX_ANDROID_STORE_PASSWORD
}

$log = Join-Path $stage ('quest-' + (Get-Date -Format yyyyMMdd-HHmmss) + '.log')
$argsForUnity = @('-batchmode', '-quit', '-projectPath', ('"' + $project + '"'),
    '-buildTarget', 'Android', '-executeMethod', $ExecuteMethod, '-logFile', ('"' + $log + '"'))
Write-Host "Quest staging project: $project"
Write-Host "Unity log: $log"
$process = Start-Process -FilePath $editor -ArgumentList $argsForUnity -PassThru -WindowStyle Hidden
$process.WaitForExit()
if ($process.ExitCode -ne 0) { throw "Unity returned $($process.ExitCode). See $log." }
if ($ExecuteMethod -eq 'FiveQuestBuild.Build') {
    if (!(Test-Path -LiteralPath $OutputPath -PathType Leaf)) { throw "Expected APK missing at $OutputPath" }
    $androidTools = Join-Path (Split-Path -Parent $editor) 'Data/PlaybackEngines/AndroidPlayer'
    $buildTools = Join-Path $androidTools 'SDK/build-tools/34.0.0'
    $java = Join-Path $androidTools 'OpenJDK/bin/java.exe'
    $signature = & $java -jar (Join-Path $buildTools 'lib/apksigner.jar') verify --verbose --print-certs $OutputPath
    if ($LASTEXITCODE -ne 0 -or ($signature -join "`n") -notmatch 'APK Signature Scheme v2\): true') {
        throw "APK signature validation failed for $OutputPath"
    }
    $aapt = Join-Path $buildTools 'aapt.exe'
    $badging = & $aapt dump badging $OutputPath
    if ($LASTEXITCODE -ne 0 -or !($badging -like "package: name='$packageId' versionCode='704' versionName='$versionName'*") -or
            $badging -notcontains "application-label:'$appLabel'" -or
            ($badging -join "`n") -notmatch "(?m)^native-code: 'arm64-v8a'\s*$") { throw 'Unexpected Quest APK identifier, version, label or ABI.' }
    $manifestTree = & $aapt dump xmltree $OutputPath AndroidManifest.xml
    if ($LASTEXITCODE -ne 0) { throw 'Could not read the APK manifest.' }
    foreach ($value in @('android.hardware.vr.headtracking', 'com.oculus.intent.category.VR',
            'com.oculus.supportedDevices', '"eureka"', 'com.oculus.vr.focusaware')) {
        if (!($manifestTree -match [regex]::Escape($value))) { throw "Quest manifest missing $value" }
    }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $apk = [IO.Compression.ZipFile]::OpenRead($OutputPath)
    try {
        foreach ($library in @('libUnityOpenXR.so', 'libopenxr_loader.so', 'libil2cpp.so')) {
            if (!$apk.GetEntry("lib/arm64-v8a/$library")) { throw "Quest APK missing $library" }
        }
        $boot = $apk.GetEntry('assets/bin/Data/boot.config')
        if (!$boot) { throw 'Unity boot settings missing from Quest APK.' }
        $reader = [IO.StreamReader]::new($boot.Open())
        try {
            if ($reader.ReadToEnd() -notmatch '(?m)^xrsdk-pre-init-library=UnityOpenXR\s*$') {
                throw 'Unity is not configured to initialize OpenXR on startup.'
            }
        } finally { $reader.Dispose() }
    } finally { $apk.Dispose() }
    $signature | Select-String -Pattern 'APK Signature Scheme v2|certificate SHA-256 digest'
    $badging | Select-String -Pattern '^package:|^sdkVersion:|^targetSdkVersion:|^native-code:'
    Get-FileHash -Algorithm SHA256 -LiteralPath $OutputPath
    Get-Item -LiteralPath $OutputPath | Select-Object FullName, Length, LastWriteTime
}
