import { useQuery } from '@tanstack/react-query';
import { useEffect, useState } from 'react';
import { Link, NavLink, Outlet, useLocation } from 'react-router';
import { api, type Session } from '../api';
import logo from '../assets/logo.svg';
import { ChangePassword } from './ChangePassword';
import { Icon, type IconName } from './Icon';
import { SettingsBar } from './SettingsBar';
import { Avatar, IconButton } from './ui';
import { plural, t, type Text } from '../settings';

const pages: { to: string; label: Text; icon: IconName }[] = [
  { to: '/', label: 'Home', icon: 'home' },
  { to: '/people', label: 'People', icon: 'person' },
  { to: '/agreements', label: 'Agreements', icon: 'lock' },
  { to: '/classes', label: 'Classes', icon: 'people' },
  { to: '/subjects', label: 'Subjects', icon: 'book' },
  { to: '/schedule', label: 'Schedule', icon: 'calendar' },
  { to: '/news', label: 'News', icon: 'news' },
  { to: '/requests', label: 'Requests', icon: 'request' },
  { to: '/activity', label: 'Activity', icon: 'clock' },
];

export function Layout({ session, onLogout }: { session: Session; onLogout: () => void }) {
  const { data } = useQuery({ queryKey: ['dashboard'], queryFn: api.dashboard });
  const waiting: Record<string, number> = { '/requests': data?.deletionRequests ?? 0, '/agreements': data?.blockedStudents ?? 0 };
  const [isChangingPassword, setIsChangingPassword] = useState(false);
  const { pathname } = useLocation();
  useEffect(() => {
    window.scrollTo(0, 0);
  }, [pathname]);

  return (
    <div className="layout">
      <aside>
        <Link to="/" className="brand">
          <img src={logo} alt="" />
          <span className="stack-2">
            <strong>{t('THE COMPANIONS SCHOOL')}</strong>
            <span>Assahaba Islamic Center</span>
          </span>
        </Link>
        <nav aria-label={t('Main')}>
          {pages.map((page) => (
            <NavLink key={page.to} to={page.to} end={page.to === '/'}>
              <Icon name={page.icon} size={22} />
              {t(page.label)}
              {waiting[page.to] > 0 && (
                <span
                  className="badge"
                  aria-label={page.to === '/agreements'
                    ? plural(waiting[page.to], '{count} student cannot log in', '{count} students cannot log in')
                    : t('{count} waiting', { count: waiting[page.to] })}
                >
                  {waiting[page.to]}
                </span>
              )}
            </NavLink>
          ))}
        </nav>
        <SettingsBar />
        <div className="account">
          <span className="person">
            <Avatar name={session.fullName} />
            <span className="stack-2">
              <span className="name">{session.fullName}</span>
              <button type="button" className="text-button" onClick={() => setIsChangingPassword(true)}>{t('Change password')}</button>
            </span>
          </span>
          <IconButton icon="logout" label={t('Log out')} className="icon-button red" onClick={onLogout} />
        </div>
      </aside>
      <main>
        <div className="page">
          <Outlet />
        </div>
      </main>
      {isChangingPassword && <ChangePassword onClose={() => setIsChangingPassword(false)} />}
    </div>
  );
}
