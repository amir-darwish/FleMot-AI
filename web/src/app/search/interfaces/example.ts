export interface Example {
  text: string;
  textLanguage: string;
  translation: string;
  translationLanguage: string;
  /** The meaning used in this sentence, in the translation language. */
  sense: string;
}
