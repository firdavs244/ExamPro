# Downloads face-api.js model weights into wwwroot/models
# Run once before `docker compose up`.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$dest = Join-Path $root 'src\ExamPro.Web\wwwroot\models'
New-Item -ItemType Directory -Force -Path $dest | Out-Null

$base = 'https://raw.githubusercontent.com/justadudewhohacks/face-api.js/master/weights'
$files = @(
    'tiny_face_detector_model-weights_manifest.json',
    'tiny_face_detector_model-shard1',
    'face_landmark_68_tiny_model-weights_manifest.json',
    'face_landmark_68_tiny_model-shard1',
    'face_recognition_model-weights_manifest.json',
    'face_recognition_model-shard1',
    'face_recognition_model-shard2'
)

foreach ($f in $files) {
    $out = Join-Path $dest $f
    if (Test-Path $out) { Write-Host "[skip] $f"; continue }
    Write-Host "[download] $f"
    Invoke-WebRequest -Uri "$base/$f" -OutFile $out -UseBasicParsing
}

# Also download face-api.min.js into wwwroot/js
$jsDest = Join-Path $root 'src\ExamPro.Web\wwwroot\js\face-api.min.js'
if (-not (Test-Path $jsDest)) {
    Write-Host '[download] face-api.min.js'
    Invoke-WebRequest -Uri 'https://raw.githubusercontent.com/justadudewhohacks/face-api.js/master/dist/face-api.min.js' -OutFile $jsDest -UseBasicParsing
}

Write-Host "Done. Models in: $dest"
