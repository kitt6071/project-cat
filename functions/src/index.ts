// Firebase Cloud Functions for Project C.A.T.
// This file contains the server-side logic for the daily feeding reset and other backend operations.

import * as functions from 'firebase-functions';
import * as admin from 'firebase-admin';

// Initialize Firebase Admin SDK
admin.initializeApp();

/**
 * Daily Feeding Reset Function
 * 
 * This scheduled function runs every day at midnight UTC (or configurable time)
 * and resets the "hasBeenFedToday" flag for all active games.
 * 
 * This is the core of the "feed once a day" mechanic, ensuring fair gameplay
 * regardless of device time zone or local clock manipulation.
 */
export const dailyFeedingReset = functions.pubsub
  .schedule('0 0 * * *') // Runs at midnight UTC every day
  .timeZone('UTC')
  .onRun(async (context) => {
    console.log('Starting daily feeding reset...');
    
    try {
      const db = admin.database();
      const gamesRef = db.ref('games');
      
      // Get all active games
      const gamesSnapshot = await gamesRef.once('value');
      const games = gamesSnapshot.val();
      
      if (!games) {
        console.log('No games found to reset.');
        return null;
      }
      
      const resetPromises: Promise<void>[] = [];
      let resetCount = 0;
      
      // Reset feeding status for each game
      for (const gameId in games) {
        const gameData = games[gameId];
        
        // Only reset games that have cat data
        if (gameData && gameData.cat) {
          const resetPromise = gamesRef
            .child(gameId)
            .child('cat')
            .child('hasBeenFedToday')
            .set(false)
            .then(() => {
              console.log(`Reset feeding status for game: ${gameId}`);
              resetCount++;
            })
            .catch((error) => {
              console.error(`Failed to reset feeding status for game ${gameId}:`, error);
            });
          
          resetPromises.push(resetPromise);
        }
      }
      
      // Wait for all resets to complete
      await Promise.all(resetPromises);
      
      console.log(`Daily feeding reset completed. Reset ${resetCount} games.`);
      
      return null;
    } catch (error) {
      console.error('Error during daily feeding reset:', error);
      throw error;
    }
  });

/**
 * Clean Inactive Games Function
 * 
 * This function runs weekly to clean up games that haven't been active
 * for a long time to prevent database bloat.
 */
export const cleanInactiveGames = functions.pubsub
  .schedule('0 2 * * 0') // Runs at 2 AM UTC every Sunday
  .timeZone('UTC')
  .onRun(async (context) => {
    console.log('Starting cleanup of inactive games...');
    
    try {
      const db = admin.database();
      const gamesRef = db.ref('games');
      
      const gamesSnapshot = await gamesRef.once('value');
      const games = gamesSnapshot.val();
      
      if (!games) {
        console.log('No games found to clean.');
        return null;
      }
      
      const now = Date.now();
      const inactiveThreshold = 30 * 24 * 60 * 60 * 1000; // 30 days in milliseconds
      const deletePromises: Promise<void>[] = [];
      let deletedCount = 0;
      
      for (const gameId in games) {
        const gameData = games[gameId];
        
        if (gameData && gameData.cat && gameData.cat.lastFedTimestamp) {
          const lastActivity = gameData.cat.lastFedTimestamp;
          const timeSinceActivity = now - lastActivity;
          
          // Delete games inactive for more than the threshold
          if (timeSinceActivity > inactiveThreshold) {
            const deletePromise = gamesRef
              .child(gameId)
              .remove()
              .then(() => {
                console.log(`Deleted inactive game: ${gameId}`);
                deletedCount++;
              })
              .catch((error) => {
                console.error(`Failed to delete game ${gameId}:`, error);
              });
            
            deletePromises.push(deletePromise);
          }
        }
      }
      
      await Promise.all(deletePromises);
      
      console.log(`Cleanup completed. Deleted ${deletedCount} inactive games.`);
      
      return null;
    } catch (error) {
      console.error('Error during cleanup:', error);
      throw error;
    }
  });

/**
 * Game Statistics Function
 * 
 * Triggered function that updates game statistics when certain events occur.
 * This can be used for analytics and player retention insights.
 */
export const updateGameStats = functions.database
  .ref('/games/{gameId}/cat')
  .onUpdate(async (change, context) => {
    const gameId = context.params.gameId;
    const before = change.before.val();
    const after = change.after.val();
    
    try {
      const db = admin.database();
      const statsRef = db.ref('stats').child(gameId);
      
      const updates: {[key: string]: any} = {
        lastUpdated: admin.database.ServerValue.TIMESTAMP
      };
      
      // Track feeding events
      if (before.hasBeenFedToday !== after.hasBeenFedToday && after.hasBeenFedToday) {
        updates.totalFeedings = admin.database.ServerValue.increment(1);
        updates.lastFeedingTime = admin.database.ServerValue.TIMESTAMP;
      }
      
      // Track happiness changes
      if (before.happiness !== after.happiness) {
        updates.lastHappinessChange = {
          from: before.happiness,
          to: after.happiness,
          timestamp: admin.database.ServerValue.TIMESTAMP
        };
      }
      
      // Track weight changes (potential overfeeding)
      if (before.weight !== after.weight && after.weight > before.weight) {
        updates.totalOverfeedingEvents = admin.database.ServerValue.increment(1);
      }
      
      await statsRef.update(updates);
      
      console.log(`Updated stats for game: ${gameId}`);
      
    } catch (error) {
      console.error(`Error updating stats for game ${gameId}:`, error);
    }
    
    return null;
  });

/**
 * Player Activity Tracking
 * 
 * Tracks when players are active for presence detection and analytics.
 */
export const trackPlayerActivity = functions.database
  .ref('/games/{gameId}/players/{playerId}')
  .onWrite(async (change, context) => {
    const gameId = context.params.gameId;
    const playerId = context.params.playerId;
    
    try {
      const db = admin.database();
      const activityRef = db.ref('activity').child(gameId).child(playerId);
      
      await activityRef.set({
        lastSeen: admin.database.ServerValue.TIMESTAMP,
        isOnline: change.after.exists()
      });
      
      console.log(`Updated activity for player ${playerId} in game ${gameId}`);
      
    } catch (error) {
      console.error(`Error tracking activity for player ${playerId}:`, error);
    }
    
    return null;
  });

/**
 * Validate Game Code Function
 * 
 * HTTP function to validate game codes before allowing players to join.
 * This prevents joining invalid or full games.
 */
export const validateGameCode = functions.https.onCall(async (data, context) => {
  // Ensure user is authenticated
  if (!context.auth) {
    throw new functions.https.HttpsError('unauthenticated', 'User must be authenticated');
  }
  
  const gameCode = data.gameCode;
  
  if (!gameCode || typeof gameCode !== 'string') {
    throw new functions.https.HttpsError('invalid-argument', 'Game code is required');
  }
  
  try {
    const db = admin.database();
    const gameRef = db.ref('games').child(gameCode);
    const gameSnapshot = await gameRef.once('value');
    
    if (!gameSnapshot.exists()) {
      return { valid: false, reason: 'Game not found' };
    }
    
    const gameData = gameSnapshot.val();
    const players = gameData.players || {};
    const playerCount = Object.keys(players).length;
    
    if (playerCount >= 2) {
      return { valid: false, reason: 'Game is full' };
    }
    
    return { 
      valid: true, 
      catName: gameData.cat?.name || 'Unknown Cat',
      playerCount: playerCount
    };
    
  } catch (error) {
    console.error('Error validating game code:', error);
    throw new functions.https.HttpsError('internal', 'Failed to validate game code');
  }
});

/**
 * Send Partner Notification Function
 * 
 * Sends push notifications when important events happen (partner activity, cat needs attention).
 */
export const sendPartnerNotification = functions.database
  .ref('/games/{gameId}/cat/happiness')
  .onUpdate(async (change, context) => {
    const gameId = context.params.gameId;
    const oldHappiness = change.before.val();
    const newHappiness = change.after.val();
    
    // Only send notification if happiness dropped significantly
    if (newHappiness < 30 && oldHappiness >= 30) {
      try {
        const db = admin.database();
        const gameRef = db.ref('games').child(gameId);
        const gameSnapshot = await gameRef.once('value');
        const gameData = gameSnapshot.val();
        
        if (gameData && gameData.players) {
          const catName = gameData.cat?.name || 'Your cat';
          
          // Send notification to all players in the game
          // (In a real implementation, you'd need to store FCM tokens)
          console.log(`Would send notification: "${catName} is feeling sad and needs attention!"`);
        }
        
      } catch (error) {
        console.error('Error sending partner notification:', error);
      }
    }
    
    return null;
  });
