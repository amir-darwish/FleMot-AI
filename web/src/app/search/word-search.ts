import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { SearchResult } from './interfaces/search-result';

@Injectable({ providedIn: 'root' })
export class WordSearch {
  private readonly http = inject(HttpClient);

  async search(word: string): Promise<SearchResult> {
    return firstValueFrom(this.http.get<SearchResult>('/api/v1/search', { params: { word } }));
  }
}
