# Changelog
All notable changes to this project will be documented in this file.

## [1.2.0] - Mobile Ready & Extensibility Update

### Added (Feature Expansion & Hooks)
- **Targeting System (Arrow Spline)**: Added `TargetingArrow.cs` to allow rendering Bezier curve splines when dragging spells that require a specific target, matching industry standards (like Slay the Spire).
- **Gameplay Effect Engine**: Upgraded `CardData` from a pure UI data container to a full gameplay engine by introducing the `ICardEffect` (`CardEffectSO`) architecture. Added `playEffects` list and `DamageEffect` as an example.
- **Card Flipping 3D Reveal**: Added `CardFlipper.cs` to provide a visually satisfying 3D rotation reveal effect, perfect for booster pack openings.
- **Template Method Hooks**: Introduced comprehensive virtual hooks (e.g., `HandleHoverStart`, `HandleDragStart`, `HandleCardDrawn`) across `CardInteraction`, `DropZone`, `CardRenderer`, `DeckManager`, and `HandManager`. This allows for safer and more granular extensibility without needing to override the entire Unity UI Event interfaces.
- **State Accessibility**: Core internal fields (such as `_myCanvas`, `_canvasGroup`, `_droppedCards`) have been changed from `private` to `protected`, granting subclasses full access to the component's state.
- **XML API Documentation**: Added English XML docs for all `protected virtual` lifecycle methods (`Awake`, `Start`, `Update`) with warnings regarding the requirement of calling the base methods to preserve core mechanics.
- **Example Subclass**: Added `CustomCardInteraction` in `Examples/` as a verifiable demonstration of the new extensibility patterns.

### Fixed & Changed
- **Mobile Support / Multi-touch**: Refactored `CardInteraction` dragging to use `PointerEventData.position` instead of the static `Input.mousePosition`, guaranteeing perfect interaction on iOS and Android devices natively.
- **Demo Performance**: Rewrote `DemoController` UI updates to use an Event-driven approach (`OnDeckCountChanged`) rather than string interpolation in `Update()`, eliminating constant Garbage Collection spikes.
- Converted Unity lifecycle methods (`Awake`, `Start`, `Update`) to `protected virtual` in core classes.
- Standardized inline comments to English XML Docs to meet premium asset standards.

## [1.1.0] - The Roguelike Integration Update

### NEW FEATURES & QOL
- **Full Art Card Support**: Added toggle to switch between Regular and Full-Art sizes in the Inspector.
- **Magnetic DropZones**: Cards now smoothly snap to the exact center of board slots using elastic easing.
- **Roguelike Integration Bridge**: Added a standalone component to easily connect map systems (like CraftMap) directly to card reward screens.

### WORKFLOW & UX
- **Major Editor UX Overhaul**: Responsive layout, checkerboard backgrounds for transparency testing, and an improved Live Preview.
- **Quick Presets**: Added a new "Roguelike Draft" 1-Click Preset to the Card Interaction inspector.
- **Welcome Window**: Updated UI with cross-integration guides and a news tab.

### BUG FIXES & OPTIMIZATIONS
- HandManager layout calculations now produce Zero-GC allocations per frame.
- Fixed UI Jitter on overlapping DropZones.
- TextFormatter Regex compilation is now cached, eliminating frame drops on initialization.
- Minor fixes to the Screen Space Camera raycasting calculations for ultra-wide monitors.

## [1.0.0] - Initial Release
- Initial release of the CraftCards framework.
