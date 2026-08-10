#!/bin/bash
# Simple launcher for the Agricultural Vision Edge Node

cd "$(dirname "$0")/.."

# Activate virtual environment if it exists
if [ -d "venv" ]; then
    source venv/bin/activate
fi

export PYTHONPATH="${PYTHONPATH}:$(pwd)/src"

python3 main.py "$@"