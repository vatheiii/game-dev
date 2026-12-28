$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)

function Invoke-KittyGitCommand {
    & git @args
    if ($LASTEXITCODE -ne 0) {
        throw "Git failed. Resolve the error above before continuing."
    }
}

# Stage only this feature's files. Recovery scenes and project settings are excluded.
$featureFiles = @(
    'Assets/Scripts/Environment/ThemeTransition.cs',
    'Assets/Scripts/Track/TrackSpawner.cs',
    'Assets/Scripts/Environment/SeasonalAppearance.cs',
    'Assets/Scripts/Environment/WinterScenery.cs',
    'Assets/Scenes/KittySurfer.unity',
    'Assets/Materials/Snowfall.mat',
    'Assets/Materials/Snowfall.mat.meta',
    'Assets/Materials/ChristmasLights.mat',
    'Assets/Materials/ChristmasLights.mat.meta',
    'Assets/Materials/ChristmasOrnaments.mat',
    'Assets/Materials/ChristmasOrnaments.mat.meta',
    'Assets/HobiSoloved/Materials/Pine1.mat',
    'Assets/HobiSoloved/Materials/Cottage1.mat',
    'Assets/HobiSoloved/Materials/Fence1.mat',
    'Assets/HobiSoloved/Materials/SnowMan.mat',
    'Assets/Tests/PlayMode/PauseFlowTest.cs',
    'Assets/Tests/PlayMode/ThemeTransitionTest.cs',
    'docs/christmas-background.md',
    'docs/christmas-polish-pr.md',
    'docs/Publish-ChristmasChanges.ps1',
    'docs/test-results'
)

Invoke-KittyGitCommand switch -c feature/christmas-polish
Invoke-KittyGitCommand add -- @featureFiles
Invoke-KittyGitCommand diff --cached --stat
# Limit the commit to these paths, including when other work was staged earlier.
Invoke-KittyGitCommand commit -m 'Polish Christmas scenery and fix Windows snowfall' -- @featureFiles
Invoke-KittyGitCommand push -u origin feature/christmas-polish

$prTitle = [Uri]::EscapeDataString('Polish Christmas scenery and fix Windows snowfall')
$prBody = [Uri]::EscapeDataString((Get-Content -LiteralPath 'docs/christmas-polish-pr.md' -Raw))
$prUrl = "https://github.com/vatheiii/game-dev/compare/main...feature/christmas-polish?expand=1&title=$prTitle&body=$prBody"
Start-Process -FilePath $prUrl
Write-Output 'The branch was pushed. Choose Create draft pull request in the browser.'
