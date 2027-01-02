import { Injectable, signal } from '@angular/core';
import en from './en.json';
import { TextKey } from './types/text-key';

@Injectable({ providedIn: 'root' })
export class Texts {
  // A signal, so every screen updates when the language can change.
  private readonly current = signal(en);

  get(key: TextKey): string {
    return this.current()[key];
  }
}
