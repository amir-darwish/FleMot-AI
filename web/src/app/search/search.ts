import { Component, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Auth } from '../shared/auth/auth';
import { Mo } from '../shared/mo/mo';
import { MoSearch } from '../shared/mo/mo-search';
import { Texts } from '../shared/texts/texts';
import { SearchResult } from './interfaces/search-result';
import { WordSearch } from './word-search';

@Component({
  selector: 'app-search',
  imports: [Mo, MoSearch],
  templateUrl: './search.html',
  styleUrl: './search.css',
})
export class Search {
  protected readonly texts = inject(Texts);
  private readonly wordSearch = inject(WordSearch);
  private readonly auth = inject(Auth);
  private readonly router = inject(Router);

  protected readonly loading = signal(false);
  protected readonly failed = signal(false);
  protected readonly result = signal<SearchResult | undefined>(undefined);

  /** The meaning, when all the sentences share the same one. */
  protected readonly sharedSense = computed(() => {
    const examples = this.result()?.examples ?? [];
    const firstSense = examples[0]?.sense;
    return examples.every((example) => example.sense === firstSense) ? firstSense : undefined;
  });

  protected async search(word: string): Promise<void> {
    // Each search counts toward the daily limit, so a double click must not send two.
    if (this.loading()) {
      return;
    }

    this.loading.set(true);
    this.failed.set(false);
    this.result.set(undefined);
    try {
      this.result.set(await this.wordSearch.search(word));
    } catch {
      this.failed.set(true);
    } finally {
      this.loading.set(false);
    }
  }

  /** Every odd part is the word itself. */
  protected splitAroundWord(sentence: string, word: string): string[] {
    return sentence.split(new RegExp(`(?<!\\p{L})(${word})(?!\\p{L})`, 'giu'));
  }

  protected async signOut(): Promise<void> {
    await this.auth.signOut();
    await this.router.navigateByUrl('/');
  }
}
