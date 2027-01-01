import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { Auth } from '../shared/auth/auth';
import { Texts } from '../shared/texts/texts';

@Component({
  selector: 'app-search',
  templateUrl: './search.html',
  styleUrl: './search.css',
})
export class Search {
  protected readonly texts = inject(Texts);
  private readonly auth = inject(Auth);
  private readonly router = inject(Router);

  protected async signOut(): Promise<void> {
    await this.auth.signOut();
    await this.router.navigateByUrl('/');
  }
}
