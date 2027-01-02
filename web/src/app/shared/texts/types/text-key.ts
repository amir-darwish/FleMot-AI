import en from '../en.json';

// Every key of en.json, so a wrong key fails the build.
export type TextKey = keyof typeof en;
