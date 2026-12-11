#!/usr/bin/env python3
"""Modding API Extractor - entry point."""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.realpath(__file__)))

from extractor.cli import main  # noqa: E402

if __name__ == "__main__":
    sys.exit(main())
