# DRONER - Game Code Architecture

## Directory Structure

The project code is organized into the following directories:

### `_Scripts/`
Main scripts folder containing all game code organized by category.

- `Managers/`: Singleton managers that handle game-wide systems
- `UI/`: All UI-related components and controllers
- `Player/`: Player-related scripts and behaviors
- `Gameplay/`: Core gameplay mechanics and systems
- `Enemies/`: Enemy AI, behavior, and combat
- `Utils/`: Helper classes and utility functions

## Design Patterns

The codebase follows these main architectural patterns:

1. **Singleton Managers**: Core systems like `GameManager`, `AudioManager`, and `TimeManager` follow the Singleton pattern for global access.

2. **Namespaces**: All scripts use the `DRONER` namespace with appropriate sub-namespaces.

3. **Event System**: Managers expose events that other scripts can subscribe to, reducing direct dependencies.

4. **Component-Based Design**: Functionality is split into focused components that can be combined.

## Key Improvements

This reorganized architecture provides several benefits:

1. **Better Organization**: Scripts are grouped by functionality, making it easier to find and maintain code.

2. **Reduced Duplication**: Shared functionality is consolidated into manager classes.

3. **Improved Maintainability**: Clear separation of concerns makes the code easier to understand and modify.

4. **Proper Singleton Implementation**: Managers now use proper singleton patterns with null checks.

5. **Enhanced Event System**: Events provide a cleaner way for systems to communicate.

## Usage Guidelines

When adding new functionality:

1. Put scripts in the appropriate folder based on their primary purpose.
2. Use the proper namespace for your script (e.g., `DRONER.Managers`).
3. Consider whether your script should be scene-specific or persistent.
4. For globally accessible functionality, extend an existing manager or create a new one if necessary.
5. Use events for communication between systems instead of direct references when possible.

## Migration Notes

When converting from the old structure:

1. Rename scripts being replaced to include "OLD" in the filename rather than deleting them
2. Update references in the Unity Inspector after moving to new scripts
3. Test thoroughly after migrating each system
