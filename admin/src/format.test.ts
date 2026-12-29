import { expect, test } from 'vitest';
import type { Lesson } from './api';
import { classList, initials, list } from './format';
import { french } from './french';
import { placeLessons } from './pages/Schedule';
import { plural, setLanguage, t } from './settings';

test('texts', () => {
  expect(list(['A', 'B', 'C'])).toBe('A, B and C');
  expect(classList(['Class A', 'Class B'])).toBe('Classes A and B');
  expect(classList(['Class A', 'Beginners'])).toBe('Class A and Beginners');
  expect(classList([])).toBe('No class yet');
  expect(initials('Fatima Zahra Alami')).toBe('FA');
  expect(initials('Fatima')).toBe('F');
});

test('lessons at the same time are next to each other', () => {
  const lesson = (id: string, startTime: string, endTime: string) => ({ id, startTime, endTime }) as Lesson;
  const placed = placeLessons([
    lesson('after', '10:00:00', '11:00:00'),
    lesson('first', '08:00:00', '10:00:00'),
    lesson('second', '09:00:00', '10:00:00'),
  ]);
  expect(placed.map(({ lesson: { id }, lane, lanes }) => [id, lane, lanes])).toEqual([
    ['first', 0, 2],
    ['second', 1, 2],
    ['after', 0, 1],
  ]);
});

test('French texts', () => {
  setLanguage('fr');
  expect(plural(0, '{count} class', '{count} classes')).toBe('0 classe');
  expect(plural(2, '{count} class', '{count} classes')).toBe('2 classes');
  expect(classList(['Class A', 'Class B'])).toBe('Classes A et B');
  expect(t('Delete {name}?', { name: 'Amine' })).toBe('Supprimer Amine\u00a0?');
});

test('a French text has the same values as the English one', () => {
  const values = (text: string) => (text.match(/\{\w+\}|\*/g) ?? []).sort();
  for (const [english, translated] of Object.entries(french)) {
    // French says "its student" without the number 1.
    if (english.startsWith('Its {count} student ')) continue;
    expect(values(translated), english).toEqual(values(english));
  }
});
