import { Injectable, signal } from '@angular/core';
import { FirebaseError, initializeApp } from 'firebase/app';
import { getAuth, GoogleAuthProvider, signInWithPopup, signOut } from 'firebase/auth';
import { firebaseConfig } from './firebase-config';

// The user changed their mind, so these are not failures.
const CANCELLED = ['auth/popup-closed-by-user', 'auth/cancelled-popup-request'];

// The only file that imports Firebase (ADR 0006).
@Injectable({ providedIn: 'root' })
export class Auth {
  private readonly firebase = getAuth(initializeApp(firebaseConfig));

  private readonly ended = signal(false);
  readonly sessionEnded = this.ended.asReadonly();

  async isSignedIn(): Promise<boolean> {
    // After a reload, Firebase needs a moment to read the saved session.
    await this.firebase.authStateReady();
    return this.firebase.currentUser !== null;
  }

  async getToken(): Promise<string | undefined> {
    await this.firebase.authStateReady();
    return this.firebase.currentUser?.getIdToken();
  }

  /** Returns false when the user closed the Google window. */
  async signInWithGoogle(): Promise<boolean> {
    this.ended.set(false);
    try {
      await signInWithPopup(this.firebase, new GoogleAuthProvider());
      return true;
    } catch (error) {
      const code = error instanceof FirebaseError ? error.code : 'unknown';
      if (CANCELLED.includes(code)) {
        return false;
      }
      // Only the code: the full error can contain account data.
      console.error('Google sign-in failed:', code);
      throw error;
    }
  }

  signOut(): Promise<void> {
    return signOut(this.firebase);
  }

  async endSession(): Promise<void> {
    await this.signOut();
    this.ended.set(true);
  }
}
