import { setLanguage, setTheme, t, useSettings, type Language } from '../settings';
import { IconButton } from './ui';

const languages: { value: Language; name: string }[] = [
  { value: 'en', name: 'English' },
  { value: 'fr', name: 'Français' },
];

/** The language and the dark mode. */
export function SettingsBar() {
  const { language, theme } = useSettings();
  const isDark = theme === 'dark';
  return (
    <div className="settings">
      <div className="languages" role="group" aria-label={t('Language')}>
        {languages.map(({ value, name }) => (
          <button key={value} type="button" lang={value} aria-pressed={value === language} onClick={() => setLanguage(value)}>
            {name}
          </button>
        ))}
      </div>
      <IconButton
        icon={isDark ? 'sun' : 'moon'}
        label={isDark ? t('Light mode') : t('Dark mode')}
        onClick={() => setTheme(isDark ? 'light' : 'dark')}
      />
    </div>
  );
}
