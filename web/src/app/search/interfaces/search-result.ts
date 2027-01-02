import { Example } from './example';

// GET /api/v1/search in docs/api-v1.md.
export interface SearchResult {
  wordEntryId: string;
  word: string;
  /** What the user typed, when the server corrected the spelling. */
  correctedFrom: string | null;
  learningLanguage: string;
  translationLanguage: string;
  examples: Example[];
}
