import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { api, type DeletionRequest } from '../api';
import { Icon } from '../components/Icon';
import { ConfirmDialog, ErrorText, Loaded, PageHeader, PersonCell, useChange } from '../components/ui';
import { date } from '../format';
import { deletionText } from './People';
import { plural, t } from '../settings';

export function Requests() {
  const requests = useQuery({ queryKey: ['requests'], queryFn: api.deletionRequests });
  const [deleted, setDeleted] = useState<DeletionRequest>();
  const keep = useChange((userId: string) => api.rejectDeletion(userId));
  const waiting = requests.data?.length ?? 0;
  return (
    <>
      <PageHeader
        title={t('Account requests')}
        text={requests.data && (waiting === 0
          ? t('Nobody is waiting for an answer')
          : plural(waiting, '{count} person asked to delete their account', '{count} people asked to delete their account'))}
      />
      <Loaded queries={[requests]}>
        {() => (
          <>
            <ErrorText error={keep.error} />
            {waiting > 0 && (
              <div className="requests">
                {requests.data!.map((request) => (
                  <article key={request.userId}>
                    <div><PersonCell person={request} showUsername size={52} to={`/people/${request.userId}`} /></div>
                    <span className="text">{t('Asked on {date}', { date: date(request.requestedAt) })}</span>
                    <div className="row">
                      <button
                        className="button grey" aria-label={t('Keep the account of {name}', { name: request.fullName })}
                        disabled={keep.isPending} onClick={() => keep.mutate(request.userId)}
                      >
                        {t('Keep account')}
                      </button>
                      <button
                        className="button danger-outline" aria-label={t('Delete the account of {name}', { name: request.fullName })}
                        onClick={() => setDeleted(request)}
                      >
                        <Icon name="trash" size={18} />{t('Delete account')}
                      </button>
                    </div>
                  </article>
                ))}
              </div>
            )}
            <p className="text narrow">
              {t('Deleting an account cannot be undone. If you keep it, the person can continue to log in as before.')}
            </p>
          </>
        )}
      </Loaded>
      {deleted && (
        <ConfirmDialog
          title={t('Delete {name}?', { name: deleted.fullName })}
          text={deletionText(deleted.role)}
          keep={t('Cancel')}
          action={t('Delete account')}
          onConfirm={() => api.acceptDeletion(deleted.userId)}
          onClose={() => setDeleted(undefined)}
        />
      )}
    </>
  );
}
