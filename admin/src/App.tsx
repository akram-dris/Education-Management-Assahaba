import { useQueryClient } from '@tanstack/react-query';
import { useEffect, useState } from 'react';
import { Route, Routes } from 'react-router';
import { readSession, saveSession, setOnExpired, type Session } from './api';
import { Layout } from './components/Layout';
import { Activity } from './pages/Activity';
import { Agreements } from './pages/Agreements';
import { ClassDetails } from './pages/ClassDetails';
import { Classes } from './pages/Classes';
import { DeleteAccount } from './pages/DeleteAccount';
import { Home } from './pages/Home';
import { Login } from './pages/Login';
import { News } from './pages/News';
import { NewsForm } from './pages/NewsForm';
import { People } from './pages/People';
import { PersonPage } from './pages/PersonPage';
import { Privacy } from './pages/Privacy';
import { Requests } from './pages/Requests';
import { Schedule } from './pages/Schedule';
import { Subjects } from './pages/Subjects';
import { PageHeader } from './components/ui';
import { t, useSettings } from './settings';

export function App() {
  useSettings();
  return (
    <Routes>
      {/* Google Play links to these two. Everybody can open them without an account. */}
      <Route path="privacy" element={<Privacy />} />
      <Route path="delete-account" element={<DeleteAccount />} />
      <Route path="*" element={<Administration />} />
    </Routes>
  );
}

function Administration() {
  const queries = useQueryClient();
  const [session, setSession] = useState(readSession);
  const [hasExpired, setHasExpired] = useState(false);

  const change = (next: Session | null, expired = false) => {
    saveSession(next);
    // Nobody may see what the previous admin loaded.
    queries.clear();
    setHasExpired(expired);
    setSession(next);
  };
  useEffect(() => setOnExpired(() => change(null, true)));

  if (!session) return <Login hasExpired={hasExpired} onLogin={change} />;

  return (
    <Routes>
      <Route element={<Layout session={session} onLogout={() => change(null)} />}>
        <Route index element={<Home />} />
        <Route path="people" element={<People session={session} />} />
        <Route path="people/:id" element={<PersonPage session={session} />} />
        <Route path="agreements" element={<Agreements />} />
        <Route path="classes" element={<Classes />} />
        <Route path="classes/:id" element={<ClassDetails />} />
        <Route path="subjects" element={<Subjects />} />
        <Route path="schedule" element={<Schedule />} />
        <Route path="news" element={<News />} />
        <Route path="news/new" element={<NewsForm key="new" />} />
        <Route path="news/:id" element={<NewsForm key="edit" />} />
        <Route path="requests" element={<Requests />} />
        <Route path="activity" element={<Activity />} />
        <Route
          path="*"
          element={<PageHeader title={t('Page not found')} text={t('This page does not exist.')} back={{ to: '/', label: t('Home') }} />}
        />
      </Route>
    </Routes>
  );
}
