#!/bin/bash
# Runs the tests. They never launch the app.
set -euo pipefail
cd "$(dirname "$0")/.."
xcodegen generate --quiet
xcodebuild -project Timbro.xcodeproj -scheme Timbro -derivedDataPath build -destination 'platform=macOS' test 2>&1 | grep -E "error:|warning: |failed|Executed|\*\* TEST" | sort -u
