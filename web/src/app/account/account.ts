import { Component, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Auth } from '../shared/auth/auth';
import { Mo } from '../shared/mo/mo';
import { Texts } from '../shared/texts/texts';
import { CurrentUser } from './current-user';

@Component({
  selector: 'app-account',
  imports: [Mo, RouterLink],
  templateUrl: './account.html',
  styleUrl: './account.css',
})
export class Account {
  /** Filled by the router, from the route's data. */
  readonly isNewAccount = input<boolean>();

  protected readonly texts = inject(Texts);
  protected readonly auth = inject(Auth);
  protected readonly failed = signal(false);

  private readonly currentUser = inject(CurrentUser);
  private readonly router = inject(Router);

  protected async continueWithGoogle(): Promise<void> {
    this.failed.set(false);
    try {
      const signedIn = await this.auth.signInWithGoogle();
      if (!signedIn) {
        return;
      }
      await this.currentUser.load();
    } catch {
      // Without this, Firebase stays signed in for a user our API does not know yet.
      await this.auth.signOut();
      this.failed.set(true);
      return;
    }
    await this.router.navigateByUrl('/search');
  }
}
