# Project C.A.T. - Setup Guide

## Unity Project Setup

### 1. Create Unity Project
1. Open Unity Hub
2. Create new 2D project named "Project CAT"
3. Copy all scripts from `Assets/Scripts/` into your Unity project

### 2. Firebase Setup

#### Firebase Console Setup
1. Go to [Firebase Console](https://console.firebase.google.com/)
2. Create new project named "project-cat"
3. Add iOS app with bundle ID: `com.yourcompany.projectcat`
4. Add Android app with package name: `com.yourcompany.projectcat`
5. Download `google-services.json` (Android) and `GoogleService-Info.plist` (iOS)
6. Place these files in your Unity `Assets/` folder

#### Enable Firebase Services
1. **Authentication**: Enable Email/Password and Anonymous sign-in
2. **Realtime Database**: Create database in test mode
3. **Cloud Functions**: Set up billing (required for scheduled functions)

### 3. Unity Firebase SDK Setup
1. Download [Firebase Unity SDK](https://firebase.google.com/download/unity)
2. Import these packages into Unity:
   - `FirebaseAuth.unitypackage`
   - `FirebaseDatabase.unitypackage`
   - `FirebaseFunctions.unitypackage`

### 4. Scene Setup

#### Create Main Scene Components:
1. **Empty GameObject**: `GameManager`
   - Add `FirebaseManager.cs`
   - Add `GameSession.cs`

2. **Cat GameObject**: 
   - Add `SpriteRenderer` with cat sprite
   - Add `Animator` component
   - Add `CatController.cs`
   - Add `CatDataSync.cs`

3. **UI Canvas**: Create with these elements:
   - Feed Button (connects to `CatController.FeedCat()`)
   - Play Button (connects to `CatController.PlayWithCat()`)
   - Pet Button (connects to `CatController.PetCat()`)
   - Status Text (shows feeding status)
   - Chat Panel (add `ChatSystem.cs`)
   - Corkboard Panel (add `CorkboardSystem.cs`)

## Firebase Cloud Functions Setup

### 1. Install Firebase CLI
```bash
npm install -g firebase-tools
firebase login
```

### 2. Initialize Functions
```bash
cd /path/to/project-cat
firebase init functions
# Select TypeScript
# Use existing project
```

### 3. Deploy Functions
```bash
cd functions
npm install
npm run deploy
```

### 4. Set Up Scheduled Functions
The daily feeding reset will automatically run at midnight UTC.

## Database Structure

Your Firebase Realtime Database will follow this structure:

```json
{
  "games": {
    "uniqueGameId": {
      "players": {
        "playerId1": true,
        "playerId2": true
      },
      "cat": {
        "name": "Mittens",
        "weight": 5.0,
        "happiness": 85,
        "hasBeenFedToday": false,
        "lastFedTimestamp": 1672531200
      },
      "corkboard": {
        "noteId1": {
          "author": "playerId1",
          "text": "Fed the cat!",
          "positionX": 100,
          "positionY": 200,
          "timestamp": 1672531500
        }
      },
      "chat": {
        "messageId1": {
          "author": "playerId1", 
          "text": "Hello!",
          "timestamp": 1672531600
        }
      }
    }
  }
}
```

## Security Rules

The database rules in `database.rules.json` ensure:
- Only game participants can read/write game data
- Players can only author their own messages/notes
- Data validation for all cat properties
- Character limits for text content

## Testing the Game

### Solo Mode Testing
1. Run the game in Unity
2. Test feeding, playing, and petting the cat
3. Verify state transitions (Idle → Playing → Idle)
4. Test overfeeding consequences

### Cooperative Mode Testing
1. Build and run on two devices/instances
2. Create a game on device 1
3. Join with the game code on device 2
4. Test real-time synchronization:
   - Feed the cat on one device, see updates on other
   - Send chat messages when both online
   - Create sticky notes and see them appear

### Firebase Functions Testing
1. Use Firebase Emulator for local testing:
```bash
firebase emulators:start
```
2. Test daily reset by manually triggering the function
3. Monitor logs for any errors

## Next Steps

After basic setup:

1. **Art Assets**: Replace placeholder sprites with actual cat artwork
2. **Audio**: Add purring, meowing, and UI sound effects  
3. **Animations**: Create cat animation states for all behaviors
4. **Shop System**: Implement furniture and toy purchasing
5. **Polish**: Add particle effects, smooth transitions, "game juice"
6. **Testing**: Conduct beta testing with real users
7. **App Store**: Prepare store listings and submit for review

## Troubleshooting

### Common Issues:
- **Firebase not connecting**: Check internet and project settings
- **Authentication failing**: Verify Auth service is enabled
- **Data not syncing**: Check database rules and user permissions
- **Cloud Functions not triggering**: Verify billing is set up

### Debug Commands:
```bash
# View function logs
firebase functions:log

# Test functions locally  
firebase emulators:start --only functions

# Check database rules
firebase database:get /games --project your-project-id
```

## Performance Considerations

- Use connection monitoring to handle offline scenarios
- Implement proper error handling for all Firebase operations
- Consider data pagination for chat messages if conversations get long
- Optimize sprite atlas usage for mobile performance
- Test on low-end devices to ensure smooth performance

This foundation provides everything needed to build the core cooperative cat-raising experience described in your research document!
