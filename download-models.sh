#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "$0")" && pwd)"
DEST="$ROOT/src/ExamPro.Web/wwwroot/models"
mkdir -p "$DEST"
BASE="https://raw.githubusercontent.com/justadudewhohacks/face-api.js/master/weights"
FILES=(
  tiny_face_detector_model-weights_manifest.json
  tiny_face_detector_model-shard1
  face_landmark_68_tiny_model-weights_manifest.json
  face_landmark_68_tiny_model-shard1
  face_recognition_model-weights_manifest.json
  face_recognition_model-shard1
  face_recognition_model-shard2
)
for f in "${FILES[@]}"; do
  if [ -f "$DEST/$f" ]; then echo "[skip] $f"; continue; fi
  echo "[download] $f"
  curl -fsSL "$BASE/$f" -o "$DEST/$f"
done
JS="$ROOT/src/ExamPro.Web/wwwroot/js/face-api.min.js"
if [ ! -f "$JS" ]; then
  echo "[download] face-api.min.js"
  curl -fsSL "https://raw.githubusercontent.com/justadudewhohacks/face-api.js/master/dist/face-api.min.js" -o "$JS"
fi
echo "Done."
