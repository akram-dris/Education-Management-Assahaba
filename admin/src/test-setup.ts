import { cleanup } from '@testing-library/react';
import { afterEach, vi } from 'vitest';
import { setLanguage, setTheme } from './settings';

// jsdom has no dialogs and does not scroll.
HTMLDialogElement.prototype.showModal = function () {
  this.open = true;
};
HTMLDialogElement.prototype.close = function () {
  this.open = false;
};
window.scrollTo = vi.fn();

afterEach(() => {
  cleanup();
  sessionStorage.clear();
  setLanguage('en');
  setTheme('light');
  localStorage.clear();
  vi.unstubAllGlobals();
});
