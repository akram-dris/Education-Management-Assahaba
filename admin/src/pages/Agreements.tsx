import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { Link } from 'react-router';
import { api, type Agreement, type AgreementStatus } from '../api';
import { Icon } from '../components/Icon';
import { Chips, Loaded, PageHeader, PersonCell, Tag } from '../components/ui';
import { date } from '../format';
import { t, type Text } from '../settings';

const filters: { value: AgreementStatus | 'All'; label: Text }[] = [
  { value: 'All', label: 'All' },
  { value: 'Waiting', label: 'Waiting' },
  { value: 'Agreed', label: 'Agreed' },
  { value: 'Refused', label: 'Refused' },
  { value: 'Withdrawn', label: 'Withdrawn' },
];
const colors: Record<AgreementStatus, string> = { Waiting: 'blue', Agreed: 'green', Refused: 'red', Withdrawn: 'red' };

export const StatusTag = ({ status }: { status: AgreementStatus }) => <Tag color={colors[status]}>{t(status)}</Tag>;

const isBlocked = (item: Agreement) => item.studentId !== null && (item.status === 'Refused' || item.status === 'Withdrawn');

export function Agreements() {
  const agreements = useQuery({ queryKey: ['agreements'], queryFn: api.agreements });
  const [status, setStatus] = useState<AgreementStatus | 'All'>('All');
  const [text, setText] = useState('');
  const search = text.trim().toLowerCase();
  return (
    <>
      <PageHeader title={t('Agreements')} text={t('What parents decided, for each child')} />
      <Loaded queries={[agreements]}>
        {() => {
          const all = agreements.data!;
          const shown = all.filter((item) => (status === 'All' || item.status === status) &&
            `${item.childName ?? ''} ${item.parentName ?? ''}`.toLowerCase().includes(search));
          return (
            <>
              {all.filter(isBlocked).map((item) => (
                <p key={item.id} className="notice red">
                  <strong>{t(item.status === 'Withdrawn' ? 'An agreement was withdrawn' : 'A parent did not agree')}</strong>
                  {t(item.status === 'Withdrawn'
                    ? '{parent} withdrew the agreement for {name} on {date}. {name} can no longer log in.'
                    : '{parent} did not agree for {name} on {date}. {name} can no longer log in.',
                  { parent: item.parentName!, name: item.childName!, date: date(item.decidedAt!) })}
                </p>
              ))}
              <div className="toolbar">
                <Chips
                  label={t('Agreement')}
                  options={filters.map(({ value, label }) => ({ value, label: t(label) }))}
                  value={status}
                  onChange={setStatus}
                />
                <div className="search">
                  <Icon name="search" />
                  <input
                    type="search" aria-label={t('Search by name')} placeholder={t('Search by name')}
                    value={text} onChange={(event) => setText(event.target.value)}
                  />
                </div>
              </div>
              {shown.length === 0 ? <p className="subtitle" role="status">{t('Nobody is in this list.')}</p> : (
                <div className="table">
                  <table aria-label={t('Agreements')}>
                    <thead>
                      <tr>
                        <th style={{ width: '27%' }}>{t('Child')}</th>
                        <th style={{ width: '23%' }}>{t('Parent')}</th>
                        <th style={{ width: '15%' }}>{t('Agreement')}</th>
                        <th style={{ width: '15%' }}>{t('Date')}</th>
                        <th style={{ width: '20%' }}>{t('Student account')}</th>
                      </tr>
                    </thead>
                    <tbody>
                      {shown.map((item) => (
                        <tr key={item.id ?? item.studentId ?? item.parentId}>
                          <th scope="row"><Child item={item} /></th>
                          <td>
                            {item.parentId
                              ? <Link to={`/people/${item.parentId}`} className="link">{item.parentName}</Link>
                              : <span className="warning">{t('No parent linked')}</span>}
                          </td>
                          <td><StatusTag status={item.status} /></td>
                          <td className="muted">{item.decidedAt ? date(item.decidedAt) : '–'}</td>
                          <td><Account item={item} /></td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
              <p className="text narrow">{t('The name of a child without an account appears here only after the parent has agreed.')}</p>
            </>
          );
        }}
      </Loaded>
    </>
  );
}

function Child({ item }: { item: Agreement }) {
  if (!item.childName) return <span className="muted">{t(item.status === 'Refused' ? 'Name not kept' : 'No name yet')}</span>;
  return (
    <PersonCell person={{ fullName: item.childName, username: '' }} to={item.studentId ? `/people/${item.studentId}` : undefined} />
  );
}

function Account({ item }: { item: Agreement }) {
  if (isBlocked(item)) return <Tag color="red">{t('Login blocked')}</Tag>;
  if (item.studentId) return <>{t('Open')}</>;
  if (item.status === 'Agreed') {
    return (
      <Link
        to={`/people?add&agreement=${item.id}`} className="link"
        aria-label={t('Create the account of {name}', { name: item.childName! })}
      >
        {t('Create account')}
      </Link>
    );
  }
  return <span className="muted">{t(item.status === 'Waiting' ? 'Not possible yet' : 'Not allowed')}</span>;
}
