#!/usr/bin/env bash
# Compila el backend Java (sin Maven/Gradle: solo JDK).
set -e
cd "$(dirname "$0")/.."
mkdir -p backend/bin
javac -encoding UTF-8 -d backend/bin $(find backend/src -name '*.java')
echo "Backend compilado en backend/bin"
