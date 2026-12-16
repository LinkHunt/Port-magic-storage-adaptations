# Original asset staging

This directory contains byte-identical PNG assets selected from `Magic storage source code/original/` for the five MSR core components and the Storage Unit foundation.

- `Assets/`: Storage Access / Crafting Unit filtering, sorting, search and recipe UI textures.
- `Components/`: original tile textures and glow/highlight sheets for Heart, Access, Crafting Access, Storage Unit and connector/component tiles.
- `Items/`: item icons for the core components, Storage Unit tiers, Storage Cores and Storage Upgrades.

These files are staged reference assets, not proof of BunnyLoader runtime loading. The original tModLoader asset path conventions have intentionally not been wired into C# yet. Before runtime use, verify BunnyLoader's content path and texture-loading rules, tile sheet frame mapping (especially StorageUnit.png), and mobile UI rendering.

Excluded from this staged set: Portable Crafting Access, tools, station content, debug/config textures, non-PNG metadata and localization files. Localization will be narrowed to keys actually used by MSR before inclusion.

Source of truth: `Magic storage source code/original/`; audit: `Magic storage rework/ASSET_AUDIT.md`.
