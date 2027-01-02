import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { Auth } from '../shared/auth/auth';
import { SearchResult } from './interfaces/search-result';
import { Search } from './search';

const answer: SearchResult = {
  wordEntryId: '9c1d4e2a-7b3f-4a8e-8d6c-1f2e3a4b5c6d',
  word: 'eau',
  correctedFrom: null,
  learningLanguage: 'fr',
  translationLanguage: 'en',
  examples: [
    {
      text: 'L’eau est froide.',
      textLanguage: 'fr',
      translation: 'The water is cold.',
      translationLanguage: 'en',
      sense: 'water',
    },
    {
      text: 'Le bateau flotte.',
      textLanguage: 'fr',
      translation: 'The boat floats.',
      translationLanguage: 'en',
      sense: 'water',
    },
  ],
};

describe('Search', () => {
  let fixture: ComponentFixture<Search>;
  let page: HTMLElement;
  let server: HttpTestingController;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: Auth, useValue: {} }],
    });
    server = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(Search);
    page = fixture.nativeElement;
    await fixture.whenStable();
  });

  function submit(word: string): void {
    page.querySelector('input')!.value = word;
    page.querySelector('form')!.dispatchEvent(new Event('submit'));
    fixture.detectChanges();
  }

  async function searchEnds(): Promise<void> {
    await vi.waitFor(() => expect(page.querySelector('app-mo-search')).toBeNull());
  }

  it('shows the sentences and highlights only the whole word', async () => {
    submit('eau');
    server.expectOne('/api/v1/search?word=eau').flush(answer);
    await searchEnds();

    const sentences = Array.from(page.querySelectorAll('.sentence'), (s) => s.textContent);
    expect(sentences).toEqual(['L’eau est froide.', 'Le bateau flotte.']);
    const highlighted = Array.from(page.querySelectorAll('.word'), (w) => w.textContent);
    expect(highlighted).toEqual(['eau']);
    expect(page.textContent).toContain('The water is cold.');
  });

  it('shows what the user typed when the spelling was corrected', async () => {
    submit('eeau');
    server.expectOne('/api/v1/search?word=eeau').flush({ ...answer, correctedFrom: 'eeau' });
    await searchEnds();

    expect(page.textContent).toContain('You typed: eeau');
  });

  it('shows Mo and sends one request while a search runs', () => {
    submit('eau');
    submit('eau');

    expect(page.querySelector('app-mo-search')).not.toBeNull();
    server.expectOne('/api/v1/search?word=eau');
  });

  it('shows a message when the search fails', async () => {
    submit('eau');
    server
      .expectOne('/api/v1/search?word=eau')
      .flush(null, { status: 503, statusText: 'Service Unavailable' });
    await searchEnds();

    expect(page.querySelector('[role="alert"]')?.textContent).toBe(
      'We could not finish this search.',
    );
  });
});
