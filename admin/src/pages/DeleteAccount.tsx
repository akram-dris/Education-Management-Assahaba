import { useMutation } from '@tanstack/react-query';
import { useState } from 'react';
import { api, type Role } from '../api';
import { PublicPage } from '../components/PublicPage';
import { ConfirmDialog, ErrorText, submit, TextField } from '../components/ui';
import { t } from '../settings';

/** Kept only while the page is open, and apart from the session of an admin. */
interface Account {
  token: string;
  fullName: string;
  role: Role;
  hasAsked: boolean;
}

/** Where people without the app ask the school to delete their account. The school answers on the page Requests. */
export function DeleteAccount() {
  const [account, setAccount] = useState<Account>();
  return (
    <PublicPage
      title={t('Delete your account')}
      text={t('For parents, students and teachers who use the app of The Companions School')}
      link={{ to: '/privacy', label: t('Privacy policy') }}
    >
      <section className="stack-6">
        <h2>{t('How it works')}</h2>
        <ol>
          <li>{t('Log in below and send your request. In the app, you can do the same in your profile, with “Delete Account”.')}</li>
          <li>{t('The school answers. Until then your account works as before, and you can cancel your request.')}</li>
          <li>{t('When the school accepts, your account is closed and you can no longer log in.')}</li>
        </ol>
      </section>
      {account
        ? <Request account={account} onChange={(hasAsked) => setAccount({ ...account, hasAsked })} onLogout={() => setAccount(undefined)} />
        : <AccountLogin onLogin={setAccount} />}
      <section className="stack-6">
        <h2>{t('What is deleted')}</h2>
        <p>{t('For a student: the account and everything in it, such as grades, homework and attendance, are deleted 30 days after the account is closed. Safety copies are deleted 14 days later. The agreement of the parent is kept without the name of the child.')}</p>
        <p>{t('To delete the account of your child, log in with the username and password of your child.')}</p>
      </section>
    </PublicPage>
  );
}

function AccountLogin({ onLogin }: { onLogin: (account: Account) => void }) {
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const login = useMutation({
    mutationFn: async () => {
      const { token, fullName, role } = await api.login(username.trim(), password);
      if (role === 'Admin') throw new Error(t('Administrators cannot delete their account here. Ask another administrator.'));
      return { token, fullName, role, hasAsked: await api.hasAskedDeletion(token) };
    },
    onSuccess: onLogin,
  });
  return (
    <form className="card" onSubmit={submit(() => login.mutate())}>
      <div className="stack-6">
        <h2>{t('Log in')}</h2>
        <p className="text">{t('Use the same username and password as in the app.')}</p>
      </div>
      <TextField
        label={t('Username')}
        icon="person"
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
        autoComplete="current-password"
        required
        value={password}
        onChange={(event) => setPassword(event.target.value)}
      />
      <ErrorText error={login.error} />
      <button className="button large" disabled={login.isPending}>{t('Log in')}</button>
      <p className="text">{t('Forgot your password? Ask the school for a new one.')}</p>
    </form>
  );
}

function Request({ account, onChange, onLogout }: {
  account: Account;
  onChange: (hasAsked: boolean) => void;
  onLogout: () => void;
}) {
  const [isAsking, setIsAsking] = useState(false);
  const cancel = useMutation({ mutationFn: () => api.cancelDeletion(account.token), onSuccess: () => onChange(false) });
  return (
    <section className="card">
      <p className="name">{t('You are logged in as {name}', { name: account.fullName })}</p>
      {account.hasAsked ? (
        <p className="notice" role="status">
          <strong>{t('Your request was sent')}</strong>
          {t('The school has not answered yet. You can still log in to the app.')}
        </p>
      ) : (
        <p role="status">
          {cancel.isSuccess
            ? t('Your request was canceled. Your account stays as it is.')
            : t('You have not asked to delete this account.')}
        </p>
      )}
      <ErrorText error={cancel.error} />
      <div className="row">
        {account.hasAsked
          ? <button className="button outline" disabled={cancel.isPending} onClick={() => cancel.mutate()}>{t('Cancel request')}</button>
          : <button className="button danger-outline" onClick={() => setIsAsking(true)}>{t('Ask to delete my account')}</button>}
        <button className="button grey" onClick={onLogout}>{t('Log out')}</button>
      </div>
      {isAsking && (
        <ConfirmDialog
          title={t('Delete your account?')}
          text={account.role === 'Parent'
            ? t('Your school has to accept first. After that you cannot log in or follow your children anymore.')
            : t('Your school has to accept first. After that you cannot log in or see your classes and homework anymore.')}
          action={t('Send request')}
          onConfirm={() => api.askDeletion(account.token)}
          onClose={() => setIsAsking(false)}
          onDone={() => {
            cancel.reset();
            setIsAsking(false);
            onChange(true);
          }}
        />
      )}
    </section>
  );
}
