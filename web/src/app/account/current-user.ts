import { HttpClient } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { UserProfile } from './interfaces/user-profile';

@Injectable({ providedIn: 'root' })
export class CurrentUser {
  private readonly http = inject(HttpClient);
  private readonly current = signal<UserProfile | undefined>(undefined);
  readonly profile = this.current.asReadonly();

  /** The first call also creates the user in our database. */
  async load(): Promise<void> {
    // Never show the previous user's data while the new one loads.
    this.current.set(undefined);
    this.current.set(await firstValueFrom(this.http.get<UserProfile>('/api/v1/me')));
  }
}
