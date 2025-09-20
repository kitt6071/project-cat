
# Project C.A.T. (Cooperative Asynchronous Tamagotchi)

An asynchronous cozy game where you and a partner raise a virtual cat together, communicating through real-time chat and virtual sticky notes.

## Core Features
- **Cooperative Cat Care**: Two players share responsibility for one virtual cat
- **Asynchronous Communication**: Sticky note corkboard system  
- **Real-time Chat**: When both players are online
- **Daily Feeding Challenge**: "Feed once a day" rule requiring coordination
- **Cozy Aesthetic**: Relaxing, stress-free gameplay experience

## Technology Stack
- **Engine**: Unity 2D
- **Backend**: Firebase (Realtime Database, Authentication, Cloud Functions)
- **Platform**: iOS & Android

## Development Setup
1. Create new Unity 2D project
2. Set up Firebase project with iOS/Android apps
3. Import Firebase Unity SDK packages:
   - FirebaseAuth.unitypackage
   - FirebaseDatabase.unitypackage  
   - FirebaseFunctions.unitypackage

## Architecture
- **FSM Pattern**: Cat behaviors managed via Finite State Machine
- **Real-time Sync**: Firebase Realtime Database for shared state
- **Modular Design**: Clean separation of concerns with interfaces

Built following the strategic blueprint for cozy gaming and relationship-building through shared virtual pet care.
