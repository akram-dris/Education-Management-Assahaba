import { locale, t, type Text } from './settings';

export const dayNames: Text[] = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];

/** For example "A, B and C". */
export function list(items: string[]): string {
  return items.length < 2 ? items.join('') : t('{items} and {last}', { items: items.slice(0, -1).join(', '), last: items.at(-1)! });
}

/** For example "Classes A and B", when every name starts with "Class". */
export function classList(names: string[]): string {
  if (names.length === 0) return t('No class yet');
  if (names.length > 1 && names.every((name) => /^class \S/i.test(name))) {
    return t('Classes {names}', { names: list(names.map((name) => name.slice(6))) });
  }
  return list(names);
}

export function initials(fullName: string): string {
  const words = fullName.trim().split(/\s+/);
  return ((words[0]?.[0] ?? '') + (words.length > 1 ? (words.at(-1)?.[0] ?? '') : '')).toUpperCase();
}

/** 08:00:00 becomes 08:00. */
export const time = (value: string) => value.slice(0, 5);
export const timeRange = (lesson: { startTime: string; endTime: string }) =>
  `${time(lesson.startTime)} – ${time(lesson.endTime)}`;
export const minutes = (value: string) => Number(value.slice(0, 2)) * 60 + Number(value.slice(3, 5));

export function date(value: string | Date): string {
  const day = new Date(value);
  const isThisYear = day.getFullYear() === new Date().getFullYear();
  return day.toLocaleDateString(locale(), { month: 'long', day: 'numeric', year: isThisYear ? undefined : 'numeric' });
}

/** For example "December 27, 2:05 PM". */
export const dateTime = (value: string) =>
  `${date(value)}, ${new Date(value).toLocaleTimeString(locale(), { hour: 'numeric', minute: '2-digit' })}`;

/** For example "Sunday, December 27". */
export function longDate(day: Date): string {
  const text = day.toLocaleDateString(locale(), { weekday: 'long', month: 'long', day: 'numeric' });
  return text[0].toUpperCase() + text.slice(1);
}

/** The same subject has the same colour on every page. */
export function subjectColor(name: string): string {
  const known: Record<string, string> = { tajweed: 'purple', arabic: 'blue', quran: 'green' };
  const colors = ['purple', 'blue', 'green', 'red'];
  const sum = [...name.toLowerCase()].reduce((total, letter) => total + letter.charCodeAt(0), 0);
  return known[name.toLowerCase()] ?? colors[sum % colors.length];
}
