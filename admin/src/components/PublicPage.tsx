import type { ReactNode } from 'react';
import { Link } from 'react-router';
import logo from '../assets/logo.svg';
import { t } from '../settings';
import { SettingsBar } from './SettingsBar';
import { usePageTitle } from './ui';

/** A page for everybody, without the menu of the administration. */
export function PublicPage({ title, text, link, children }: {
  title: string;
  text?: string;
  link: { to: string; label: string };
  children: ReactNode;
}) {
  usePageTitle(title, t('The Companions School'));
  return (
    <div className="public">
      <header>
        <div className="brand">
          <img src={logo} alt="" />
          <strong className="green-text">{t('The Companions School')}</strong>
        </div>
        <SettingsBar />
      </header>
      <main>
        <div className="stack-6">
          <h1>{title}</h1>
          {text && <p className="subtitle">{text}</p>}
        </div>
        {children}
      </main>
      <footer><Link className="link" to={link.to}>{link.label}</Link></footer>
    </div>
  );
}
