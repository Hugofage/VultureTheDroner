# DRONER Game Code Migration Guide

## Introduction
This document provides instructions for migrating from the old project structure to the new, optimized architecture. The new structure uses namespaces, proper coding patterns, and a more organized folder layout.

## How to Migrate

### Step 1: Import New Scripts
- All new scripts are in the `Assets/_Scripts` folder, organized into subdirectories.
- Do NOT delete the old scripts yet - they've been renamed with the prefix "OLD_" to avoid conflicts.

### Step 2: Update Scene References
For each scene in your project:

1. Find GameObjects that reference the old scripts
2. Replace them with the equivalent new scripts:
   - Replace `OLD_TimeTracker` with `DRONER.Managers.TimeManager`
   - Replace `OLD_DayCounter` with `DRONER.UI.DayNotificationManager`
   - Replace `OLD_TimeDisplay` with `DRONER.UI.TimeDisplay`
   - Replace `OLD_AudioManager` with `DRONER.Managers.AudioManager`
   - Replace `OLD_LoadGameHandler` and `OLD_NewGameHandler` with `DRONER.UI.MainMenuController`
   - Replace `OLD_SceneProgress` with `DRONER.UI.SceneLoader`

### Step 3: Manager Setup
Add these manager prefabs to your scenes (preferably in a "Managers" empty GameObject):

1. In your first scene (e.g., Main Menu), add:
   - GameManager
   - AudioManager
   - SaveManager
   - TimeManager (if needed)

2. The managers use the singleton pattern and will persist between scenes.

### Step 4: Main Menu Setup
1. In your main menu scene, find the menu canvas
2. Add the `DRONER.UI.MainMenuController` component
3. Connect the necessary UI elements (panels, buttons)

### Step 5: Remove Old Scripts
After confirming everything works with the new scripts:
1. Delete all scripts with the "OLD_" prefix

## Important Notes

### Save System
- The game now automatically saves at the end of each day
- There is only one save slot as requested
- The save system uses PlayerPrefs for simplicity

### Audio System
- The new AudioManager supports master, music, and SFX volume control
- Volume settings are saved between sessions

### Compatibility Layer
- The new `TimeDisplay` script can function without TimeManager by showing real system time
- UI scripts have null checks to avoid errors with missing references

### Testing
- Test each scene after migration before moving to the next
- Check that day changes work
- Verify that game save/load functions correctly
- Test the settings UI to ensure volume controls work
