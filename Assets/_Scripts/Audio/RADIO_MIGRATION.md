# Enhanced Radio System Integration Guide

## Overview
The radio functionality from the old system has been integrated into the new `AudioManager` with improved features. The new system:

1. Supports multiple radio channels with day-specific content
2. Includes subtitle display functionality
3. Uses the centralized AudioManager for consistent volume control
4. Works with the TimeManager for day/time tracking

## Migration Steps

### 1. Setup AudioManager Prefab
Create a prefab with the AudioManager component and add these references:
- **Audio Sources**: Add separate AudioSources for music, ambient, SFX, and radio
- **Subtitle Display**: Assign your TMP_Text component for subtitles
- **Radio Channels**: Configure your radio channels with tracks and subtitle JSON files

### 2. Replace Old Scripts
- Replace `RadioManager` with updated `AudioManager`
- Replace `PositionRadioController` with `RadioPositionController`

### 3. Update References
In scenes where the radio system was used:
1. Find the GameObject with the old `RadioManager`
2. Remove the old components
3. Add reference to the new AudioManager singleton or ensure the AudioManager prefab is in your scene

### 4. Configure Channel Ranges
For objects that control radio channel selection based on position:
1. Add the new `RadioPositionController` component
2. Configure channel ranges to match your existing setup

## Comparison with Old System

### What's Similar:
- Same basic functionality for channel selection based on position
- Maintains subtitle display from JSON files
- Day-specific content selection

### What's Improved:
- Integrated into centralized AudioManager
- Uses TimeManager for accurate day/time tracking
- Cleaner code with better organization
- Improved error handling and fallbacks
- Volume control through audio mixer

## Technical Notes

### Subtitle JSON Format
The subtitle JSON format remains the same:
```json
{
  "subtitles": [
    {
      "startTime": 0.0,
      "endTime": 5.0,
      "text": "Subtitle text here",
      "hexColor": "#FFFFFF"
    },
    ...
  ]
}
```

### Channel Configuration
Configure radio channels in the AudioManager inspector:
- Each channel has a name and array of day-specific content
- Each day entry has an audio track and optional subtitle JSON file
