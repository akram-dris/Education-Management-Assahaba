import { useMutation } from '@tanstack/react-query';
import { useState } from 'react';
import { api, type Session } from '../api';
import pattern from '../assets/login_pattern.svg';
import logo from '../assets/logo.svg';
import { SettingsBar } from '../components/SettingsBar';
import { ErrorText, submit, TextField, usePageTitle } from '../components/ui';
import { t } from '../settings';

export function Login({ hasExpired, onLogin }: { hasExpired: boolean; onLogin: (session: Session) => void }) {
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  usePageTitle(t('Log in'));

  const login = useMutation({
    mutationFn: async () => {
      const session = await api.login(username.trim(), password);
      if (session.role !== 'Admin') {
        throw new Error(t('This website is only for administrators. Use the mobile app with this account.'));
      }
      return session;
    },
    onSuccess: onLogin,
  });

  return (
    <div className="login">
      <div className="login-brand">
        <img src={pattern} alt="" className="pattern" />
        <img src={logo} alt="" className="logo" />
        <div className="stack-6">
          <span className="school">{t('The Companions School')}</span>
          <span className="center">Assahaba Islamic Center</span>
        </div>
      </div>
      <main>
        <SettingsBar />
        <form onSubmit={submit(() => login.mutate())}>
          <div className="stack-6">
            <h1>{t('School administration')}</h1>
            <p className="subtitle">{t('Log in to manage people, classes and news')}</p>
          </div>
          {hasExpired && !login.error && <p className="notice" role="status">{t('Your session has ended. Log in again.')}</p>}
          <TextField
            label={t('Username')}
            icon="person"
            placeholder={t('Enter your username')}
            autoComplete="username"
            autoCapitalize="none"
            required
            value={username}
            onChange={(event) => setUsername(event.target.value)}
          />
          <TextField
            label={t('Password')}
            icon="lock"
            type="password"
            placeholder={t('Enter your password')}
            autoComplete="current-password"
            required
            value={password}
            onChange={(event) => setPassword(event.target.value)}
          />
          <ErrorText error={login.error} />
          <button className="button large" disabled={login.isPending}>{t('Log in')}</button>
          <p className="text">{t('Teachers, students and parents use the mobile app.')}</p>
        </form>
      </main>
    </div>
  );
}
