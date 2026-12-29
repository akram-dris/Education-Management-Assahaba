import { useSyncExternalStore } from 'react';
import { french, frenchServerErrors } from './french';

export type Language = 'en' | 'fr';
export type Theme = 'light' | 'dark';
/** An English text that has a translation. */
export type Text = keyof typeof french;

const languageKey = 'assahaba-admin-language';
const themeKey = 'assahaba-admin-theme';

/** What the admin chose before, or else the language of the browser. */
function firstLanguage(): Language {
  const saved = localStorage.getItem(languageKey);
  if (saved === 'en' || saved === 'fr') return saved;
  return navigator.language.startsWith('fr') ? 'fr' : 'en';
}

let settings: { language: Language; theme: Theme } = {
  language: firstLanguage(),
  // The script in index.html sets it before the page is drawn, so a dark page never starts white.
  theme: document.documentElement.dataset.theme === 'dark' ? 'dark' : 'light',
};
document.documentElement.lang = settings.language;

const listeners = new Set<() => void>();
function subscribe(listener: () => void) {
  listeners.add(listener);
  return () => void listeners.delete(listener);
}
function change(next: Partial<typeof settings>) {
  settings = { ...settings, ...next };
  listeners.forEach((listener) => listener());
}

/** The app uses this at the top, so every text changes together with the language. */
export const useSettings = () => useSyncExternalStore(subscribe, () => settings);

export function setLanguage(language: Language) {
  localStorage.setItem(languageKey, language);
  document.documentElement.lang = language;
  change({ language });
}

export function setTheme(theme: Theme) {
  localStorage.setItem(themeKey, theme);
  document.documentElement.dataset.theme = theme;
  change({ theme });
}

/** The locale for dates. */
export const locale = () => (settings.language === 'fr' ? 'fr-FR' : 'en-US');

/** French keeps these signs on the same line as the word next to them. */
const keepTogether = (text: string) => text.replace(/ (?=[?!:;»])|(?<=«) /g, '\u00a0');

/** The text in the chosen language. `{name}` in a text is replaced by `values.name`. */
export function t(text: Text, values: Record<string, string | number> = {}): string {
  const translated = settings.language === 'fr' ? keepTogether(french[text]) : text;
  return translated.replace(/\{(\w+)\}/g, (_, name: string) => String(values[name]));
}

/** The text for one or for several. `{count}` is the number. French also uses the singular for 0. */
export function plural(count: number, one: Text, many: Text, values: Record<string, string | number> = {}): string {
  const isOne = count === 1 || (count === 0 && settings.language === 'fr');
  return t(isOne ? one : many, { count, ...values });
}

/** The backend answers in English. A message without a translation stays as it is. */
export const serverError = (message: string) =>
  settings.language === 'fr' ? keepTogether(frenchServerErrors[message] ?? message) : message;
